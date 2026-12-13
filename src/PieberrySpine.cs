using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSpine;
using Il2CppSpine.Unity;
using MelonLoader;
using UnityEngine;

namespace Bubu
{
    public partial class Main
    {
        private const string PieberryTarget = "char_3_magic";
        private const string OriginalMagicSkeletonHash =
            "F5AD49892073963249F69A0D9B10A5CEE6A3137F5C8CC61B1213717A21CC64CA";
        private static SkinSettings _pieberrySettings;
        private static Il2CppStructArray<byte> _pieberryBytes;
        private sealed record OriginalAtlas(Il2CppReferenceArray<AtlasAssetBase> Assets, SpineAtlasAsset Candidate,
            Material Material, Texture OriginalTexture, Texture2D CandidateTexture);
        private static readonly Dictionary<IntPtr, OriginalAtlas> OriginalMagicAtlases = new();
        private sealed class PieberryRead
        {
            internal PieberryRead Previous;
            internal bool Supplied;
        }
        [ThreadStatic] private static PieberryRead _pieberryRead;
        private bool _logPieberryRenderer;
        private static bool _pieberryFailed;

        private static bool PieberrySelected => _pieberrySettings?.Active?.IsPreset == true;

        private void InstallPieberryHooks()
        {
            _pieberrySettings = Array.Find(_settings, row => row.Character.Id == PieberryTarget);
            try
            {
                _pieberryBytes = new Il2CppStructArray<byte>(ReadPieberryResource(".skel"));
                HarmonyInstance.Patch(AccessTools.Method(typeof(SkeletonDataAsset), "ReadSkeletonData",
                        new[] { typeof(Il2CppStructArray<byte>), typeof(AttachmentLoader), typeof(float) }),
                    prefix: new HarmonyMethod(typeof(Main), nameof(SupplyPieberryBytes)));
                HarmonyInstance.Patch(AccessTools.Method(typeof(SkeletonDataAsset), "GetSkeletonData", new[] { typeof(bool) }),
                    prefix: new HarmonyMethod(typeof(Main), nameof(PrepareMagicSkeleton)),
                    finalizer: new HarmonyMethod(typeof(Main), nameof(FinishMagicSkeleton)));
                HarmonyInstance.Patch(AccessTools.Method(typeof(SkeletonDataAsset), "GetAnimationStateData", Type.EmptyTypes),
                    prefix: new HarmonyMethod(typeof(Main), nameof(SyncMagicAnimationState)));
            }
            catch (Exception ex)
            {
                _pieberryFailed = true;
                MelonLogger.Warning($"[Bubu] 派莓 Spine 接口不可用：{ex.Message}");
            }
        }

        private static bool IsMagicAsset(SkeletonDataAsset asset) =>
            asset != null && asset.name == PieberryTarget + "_SkeletonData";

        private static bool HasPieberryData(SkeletonDataAsset asset) =>
            asset != null && OriginalMagicAtlases.ContainsKey(asset.Pointer);

        private static void RestoreMagicSkeleton(SkeletonDataAsset asset)
        {
            if (!OriginalMagicAtlases.Remove(asset.Pointer, out var original)) return;
            if (original.Material != null && original.Material.mainTexture == original.CandidateTexture)
                original.Material.mainTexture = original.OriginalTexture;
            asset.atlasAssets = original.Assets;
            asset.Clear();
            if (original.Candidate != null)
            {
                UnityEngine.Object.Destroy(original.Candidate.atlasFile);
                UnityEngine.Object.Destroy(original.Candidate);
            }
            UnityEngine.Object.Destroy(original.CandidateTexture);
        }

        private static void SyncMagicAnimationState(SkeletonDataAsset __instance)
        {
            if (IsMagicAsset(__instance) && HasPieberryData(__instance) != (PieberrySelected && !_pieberryFailed))
                __instance.GetSkeletonData(true);
        }

        private static void PrepareMagicSkeleton(SkeletonDataAsset __instance, out PieberryRead __state)
        {
            __state = null;
            if (_pieberryFailed || !PieberrySelected)
            {
                if (HasPieberryData(__instance)) RestoreMagicSkeleton(__instance);
                return;
            }
            if (!IsMagicAsset(__instance) || (HasPieberryData(__instance) && __instance.skeletonData != null)) return;
            try
            {
                var bytes = __instance.skeletonJSON?.bytes ?? throw new InvalidDataException("缺少原版骨架。");
                string hash = Convert.ToHexString(SHA256.HashData((ReadOnlySpan<byte>)bytes));
                if (hash != OriginalMagicSkeletonHash)
                    throw new InvalidDataException("魔法师玛莉嘉原版骨架与候选的目标版本不符。");

                if (!OriginalMagicAtlases.TryGetValue(__instance.Pointer, out var original))
                {
                    var sourceAtlas = __instance.atlasAssets?[0]?.TryCast<SpineAtlasAsset>();
                    if (sourceAtlas == null || sourceAtlas.materials.Length != 1)
                        throw new InvalidDataException("原版战斗图集结构不符。");
                    var material = sourceAtlas.materials[0];
                    var originalTexture = material.mainTexture;
                    var candidateAtlas = CreatePieberryAtlas(material, out var candidateTexture);
                    original = new OriginalAtlas(__instance.atlasAssets, candidateAtlas, material, originalTexture, candidateTexture);
                    OriginalMagicAtlases.Add(__instance.Pointer, original);
                }
                var candidate = new Il2CppReferenceArray<AtlasAssetBase>(1);
                candidate[0] = original.Candidate;
                __instance.Clear();
                __instance.atlasAssets = candidate;
                original.Material.mainTexture = original.CandidateTexture;
                __state = new PieberryRead { Previous = _pieberryRead };
                _pieberryRead = __state;
            }
            catch (Exception ex)
            {
                RestoreMagicSkeleton(__instance);
                _pieberryFailed = true;
                MelonLogger.Warning($"[Bubu] 派莓加载失败，恢复原版：{ex.Message}");
            }
        }

        private static void SupplyPieberryBytes(ref Il2CppStructArray<byte> __0)
        {
            if (_pieberryRead == null || _pieberryRead.Supplied) return;
            __0 = _pieberryBytes;
            _pieberryRead.Supplied = true;
        }

        private static Exception FinishMagicSkeleton(SkeletonDataAsset __instance, ref SkeletonData __result,
            PieberryRead __state, Exception __exception)
        {
            if (__state == null) return __exception;
            _pieberryRead = __state.Previous;
            if (__state.Supplied && __exception == null && __result != null && __result.Bones.Count == 57 && __result.Slots.Count == 28 && 
                __result.FindBone("cloth") != null && __result.FindSlot("cloth_back") != null &&
                __result.FindSlot("cloth") != null && __result.FindSlot("cloth_L") != null &&
                __result.Animations.Count == 30 && __result.FindSkin("origin") != null &&
                __result.FindSkin("hexie") != null)
            {
                MelonLogger.Msg($"[Bubu] 派莓 R36 (57骨/28槽/30动作) 已装配到 {__instance.name}，保留原战斗材质。");
                return null;
            }

            _pieberryFailed = true;
            RestoreMagicSkeleton(__instance);
            MelonLogger.Warning($"[Bubu] 派莓原生装配失败，恢复原版：{__exception?.Message ?? "候选骨架不完整"}");
            try
            {
                __result = __instance.GetSkeletonData(true);
                return null;
            }
            catch (Exception ex) { return ex; }
        }

        private void LogPieberryBattleRenderer()
        {
            if (!_logPieberryRenderer || !PieberrySelected || _pieberryFailed) return;
            try
            {
                foreach (var renderer in UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>())
                {
                    if (!renderer.isActiveAndEnabled || !HasPieberryData(renderer.skeletonDataAsset) ||
                        renderer.skeleton == null) continue;
                    var slots = renderer.skeleton.Slots;
                    int attached = 0;
                    for (int i = 0; i < slots.Count; i++)
                        if (slots.Items[i]?.Attachment != null) attached++;
                    var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    var material = renderer.GetComponent<MeshRenderer>()?.sharedMaterial;
                    if (mesh == null || mesh.vertexCount == 0) continue;
                    MelonLogger.Msg($"[Bubu] 派莓 R36 局内渲染：object={renderer.name} skin={renderer.skeleton.skin?.name} " +
                        $"attachments={attached} vertices={mesh.vertexCount} material={material?.name} " +
                        $"shader={material?.shader?.name} texture={material?.mainTexture?.name}");
                    _logPieberryRenderer = false;
                    return;
                }
            }
            catch (Exception ex)
            {
                _logPieberryRenderer = false;
                MelonLogger.Warning($"[Bubu] 无法读取派莓渲染状态：{ex.Message}");
            }
        }

        private static SpineAtlasAsset CreatePieberryAtlas(Material reference, out Texture2D candidateTexture)
        {
            var original = reference.mainTexture;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "__mdsrc_pieberry", hideFlags = HideFlags.DontUnloadUnusedAsset
            };
            Material material = null;
            TextAsset labels = null;
            SpineAtlasAsset asset = null;
            try
            {
                if (!ImageConversion.LoadImage(texture, ReadPieberryResource(".png"), true) ||
                    texture.width != 2048 || texture.height != 1024)
                    throw new InvalidDataException("派莓图集 PNG 尺寸不符。");
                if (original != null)
                {
                    texture.filterMode = original.filterMode;
                    texture.wrapMode = original.wrapMode;
                    texture.anisoLevel = original.anisoLevel;
                }
                material = new Material(reference)
                {
                    name = PieberryTarget, mainTexture = texture, hideFlags = HideFlags.DontUnloadUnusedAsset
                };
                // Spine resolves each atlas page by mainTexture.name. Keep the
                // private name out of BuBu's regular texture replacement scan.
                using var atlasText = new StringReader(System.Text.Encoding.UTF8.GetString(ReadPieberryResource(".atlas")));
                string page;
                do { page = atlasText.ReadLine(); } while (page != null && string.IsNullOrWhiteSpace(page));
                if (page != PieberryTarget + ".png")
                    throw new InvalidDataException("派莓图集页名不符。");
                labels = new TextAsset("\n" + texture.name + ".png\n" + atlasText.ReadToEnd())
                {
                    name = PieberryTarget + "_pieberry_atlas", hideFlags = HideFlags.DontUnloadUnusedAsset
                };
                asset = ScriptableObject.CreateInstance<SpineAtlasAsset>();
                asset.hideFlags = HideFlags.DontUnloadUnusedAsset;
                asset.atlasFile = labels;
                asset.materials = new Il2CppReferenceArray<Material>(1);
                asset.materials[0] = material;
                var atlas = asset.GetAtlas();
                if (atlas == null || atlas.pages.Count != 1)
                    throw new InvalidDataException("派莓图集无法解析为单页。");
                var loadedMaterial = atlas.pages[0].rendererObject?.TryCast<Material>();
                if (loadedMaterial == null || loadedMaterial.mainTexture != texture)
                    throw new InvalidDataException($"派莓图集页 {atlas.pages[0].name} 未绑定候选贴图 {texture.name}。");
                // Keep the original material identity for the game's stencil and renderer overrides.
                atlas.pages[0].rendererObject = reference;
                asset.materials[0] = reference;
                UnityEngine.Object.Destroy(material);
                candidateTexture = texture;
                return asset;
            }
            catch
            {
                if (asset != null) UnityEngine.Object.Destroy(asset);
                if (labels != null) UnityEngine.Object.Destroy(labels);
                if (material != null) UnityEngine.Object.Destroy(material);
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        private static byte[] ReadPieberryResource(string extension)
        {
            string resource = "Bubu.PresetAtlas." + PieberryTarget + extension;
            using var stream = typeof(Main).Assembly.GetManifestResourceStream(resource)
                ?? throw new FileNotFoundException(resource);
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            return bytes.ToArray();
        }
    }
}

