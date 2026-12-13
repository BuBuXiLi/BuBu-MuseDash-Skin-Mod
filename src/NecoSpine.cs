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
        private const string NecoTarget = "char_1_worker";
        // Harmony scopes __state by declaring type. Keep each preset independent.
        private static class NecoSpine
        {
            private const string OriginalWorkerSkeletonHash =
                "768BADCA865119FE7BB7C83EAD786E67AB9C706D20926C0187DC2FD8B12E021C";
            private static SkinSettings _necoSettings;
            private static Il2CppStructArray<byte> _necoBytes;
            private sealed record OriginalAtlas(Il2CppReferenceArray<AtlasAssetBase> Assets, SpineAtlasAsset Candidate,
                Material Material, Texture OriginalTexture, Texture2D CandidateTexture);
            private static readonly Dictionary<IntPtr, OriginalAtlas> OriginalWorkerAtlases = new();
            private sealed class NecoRead
            {
                internal NecoRead Previous;
                internal bool Supplied;
            }
            [ThreadStatic] private static NecoRead _necoRead;
            internal static bool _logNecoRenderer;
            private static bool _necoFailed;

            private static bool NecoSelected => _necoSettings?.Active?.IsPreset == true;

            internal static void InstallNecoHooks(Main owner)
            {
                _necoSettings = Array.Find(owner._settings, row => row.Character.Id == NecoTarget);
                try
                {
                    _necoBytes = new Il2CppStructArray<byte>(ReadNecoResource(".skel"));
                    owner.HarmonyInstance.Patch(AccessTools.Method(typeof(SkeletonDataAsset), "ReadSkeletonData",
                            new[] { typeof(Il2CppStructArray<byte>), typeof(AttachmentLoader), typeof(float) }),
                        prefix: new HarmonyMethod(typeof(NecoSpine), nameof(SupplyNecoBytes)));
                    owner.HarmonyInstance.Patch(AccessTools.Method(typeof(SkeletonDataAsset), "GetSkeletonData", new[] { typeof(bool) }),
                        prefix: new HarmonyMethod(typeof(NecoSpine), nameof(PrepareWorkerSkeleton)),
                        finalizer: new HarmonyMethod(typeof(NecoSpine), nameof(FinishWorkerSkeleton)));
                    owner.HarmonyInstance.Patch(AccessTools.Method(typeof(SkeletonDataAsset), "GetAnimationStateData", Type.EmptyTypes),
                        prefix: new HarmonyMethod(typeof(NecoSpine), nameof(SyncWorkerAnimationState)));
                }
                catch (Exception ex)
                {
                    _necoFailed = true;
                    MelonLogger.Warning($"[Bubu] 猫姬 Spine 接口不可用：{ex.Message}");
                }
            }

            private static bool IsWorkerAsset(SkeletonDataAsset asset) =>
                asset != null && asset.name == NecoTarget + "_SkeletonData";

            private static bool HasNecoData(SkeletonDataAsset asset) =>
                asset != null && OriginalWorkerAtlases.ContainsKey(asset.Pointer);

            private static void RestoreWorkerSkeleton(SkeletonDataAsset asset)
            {
                if (!OriginalWorkerAtlases.Remove(asset.Pointer, out var original)) return;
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

            private static void SyncWorkerAnimationState(SkeletonDataAsset __instance)
            {
                if (IsWorkerAsset(__instance) && HasNecoData(__instance) != (NecoSelected && !_necoFailed))
                    __instance.GetSkeletonData(true);
            }

            private static void PrepareWorkerSkeleton(SkeletonDataAsset __instance, out NecoRead __state)
            {
                __state = null;
                if (!IsWorkerAsset(__instance)) return;
                if (_necoFailed || !NecoSelected)
                {
                    if (HasNecoData(__instance)) RestoreWorkerSkeleton(__instance);
                    return;
                }
                if (HasNecoData(__instance) && __instance.skeletonData != null) return;
                try
                {
                    var bytes = __instance.skeletonJSON?.bytes ?? throw new InvalidDataException("缺少原版骨架。");
                    string hash = Convert.ToHexString(SHA256.HashData((ReadOnlySpan<byte>)bytes));
                    if (hash != OriginalWorkerSkeletonHash)
                        throw new InvalidDataException("打工战士凛原版骨架与候选的目标版本不符。");

                    if (!OriginalWorkerAtlases.TryGetValue(__instance.Pointer, out var original))
                    {
                        var sourceAtlas = __instance.atlasAssets?[0]?.TryCast<SpineAtlasAsset>();
                        if (sourceAtlas == null || sourceAtlas.materials.Length != 1)
                            throw new InvalidDataException("原版战斗图集结构不符。");
                        var material = sourceAtlas.materials[0];
                        var originalTexture = material.mainTexture;
                        var candidateAtlas = CreateNecoAtlas(material, out var candidateTexture);
                        original = new OriginalAtlas(__instance.atlasAssets, candidateAtlas, material, originalTexture, candidateTexture);
                        OriginalWorkerAtlases.Add(__instance.Pointer, original);
                    }
                    var candidate = new Il2CppReferenceArray<AtlasAssetBase>(1);
                    candidate[0] = original.Candidate;
                    __instance.Clear();
                    __instance.atlasAssets = candidate;
                    original.Material.mainTexture = original.CandidateTexture;
                    __state = new NecoRead { Previous = _necoRead };
                    _necoRead = __state;
                }
                catch (Exception ex)
                {
                    RestoreWorkerSkeleton(__instance);
                    _necoFailed = true;
                    MelonLogger.Warning($"[Bubu] 猫姬加载失败，恢复原版：{ex.Message}");
                }
            }

            private static void SupplyNecoBytes(ref Il2CppStructArray<byte> __0)
            {
                if (_necoRead == null || _necoRead.Supplied) return;
                __0 = _necoBytes;
                _necoRead.Supplied = true;
            }

            private static Exception FinishWorkerSkeleton(SkeletonDataAsset __instance, ref SkeletonData __result,
                NecoRead __state, Exception __exception)
            {
                if (__state == null) return __exception;
                _necoRead = __state.Previous;
                if (__state.Supplied && __exception == null && __result != null && __result.Bones.Count == 58 &&
                    __result.Slots.Count == 38 && __result.FindBone("cat_tail") != null &&
                    __result.FindBone("cat_skirt") != null && __result.FindBone("mini_grip") != null &&
                    __result.FindSlot("weapon") != null && __result.Animations.Count == 30 &&
                    __result.FindSkin("default") != null)
                {
                    MelonLogger.Msg($"[Bubu] 猫姬 R13 (58骨/38槽/30动作) 已装配到 {__instance.name}，保留原战斗材质。");
                    return null;
                }

                _necoFailed = true;
                RestoreWorkerSkeleton(__instance);
                MelonLogger.Warning($"[Bubu] 猫姬原生装配失败，恢复原版：{__exception?.Message ?? "候选骨架不完整"}");
                try
                {
                    __result = __instance.GetSkeletonData(true);
                    return null;
                }
                catch (Exception ex) { return ex; }
            }

            internal static void LogNecoBattleRenderer()
            {
                if (!_logNecoRenderer || !NecoSelected || _necoFailed) return;
                try
                {
                    foreach (var renderer in UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>())
                    {
                        if (!renderer.isActiveAndEnabled || !HasNecoData(renderer.skeletonDataAsset) ||
                            renderer.skeleton == null) continue;
                        var slots = renderer.skeleton.Slots;
                        int attached = 0;
                        for (int i = 0; i < slots.Count; i++)
                            if (slots.Items[i]?.Attachment != null) attached++;
                        var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                        var material = renderer.GetComponent<MeshRenderer>()?.sharedMaterial;
                        if (mesh == null || mesh.vertexCount == 0) continue;
                        MelonLogger.Msg($"[Bubu] 猫姬 R13 局内渲染：object={renderer.name} skin={renderer.skeleton.skin?.name} " +
                            $"attachments={attached} vertices={mesh.vertexCount} material={material?.name} " +
                            $"shader={material?.shader?.name} texture={material?.mainTexture?.name}");
                        _logNecoRenderer = false;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    _logNecoRenderer = false;
                    MelonLogger.Warning($"[Bubu] 无法读取猫姬渲染状态：{ex.Message}");
                }
            }

            private static SpineAtlasAsset CreateNecoAtlas(Material reference, out Texture2D candidateTexture)
            {
                var original = reference.mainTexture;
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    name = "__mdsrc_neco", hideFlags = HideFlags.DontUnloadUnusedAsset
                };
                Material material = null;
                TextAsset labels = null;
                SpineAtlasAsset asset = null;
                try
                {
                    if (!ImageConversion.LoadImage(texture, ReadNecoResource(".png"), true) ||
                        texture.width != 2048 || texture.height != 512)
                        throw new InvalidDataException("猫姬图集 PNG 尺寸不符。");
                    if (original != null)
                    {
                        texture.filterMode = original.filterMode;
                        texture.wrapMode = original.wrapMode;
                        texture.anisoLevel = original.anisoLevel;
                    }
                    material = new Material(reference)
                    {
                        name = NecoTarget, mainTexture = texture, hideFlags = HideFlags.DontUnloadUnusedAsset
                    };
                    // Spine resolves each atlas page by mainTexture.name. Keep the
                    // private name out of BuBu's regular texture replacement scan.
                    using var atlasText = new StringReader(System.Text.Encoding.UTF8.GetString(ReadNecoResource(".atlas")));
                    string page;
                    do { page = atlasText.ReadLine(); } while (page != null && string.IsNullOrWhiteSpace(page));
                    if (page != NecoTarget + ".png")
                        throw new InvalidDataException("猫姬图集页名不符。");
                    labels = new TextAsset("\n" + texture.name + ".png\n" + atlasText.ReadToEnd())
                    {
                        name = NecoTarget + "_neco_atlas", hideFlags = HideFlags.DontUnloadUnusedAsset
                    };
                    asset = ScriptableObject.CreateInstance<SpineAtlasAsset>();
                    asset.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    asset.atlasFile = labels;
                    asset.materials = new Il2CppReferenceArray<Material>(1);
                    asset.materials[0] = material;
                    var atlas = asset.GetAtlas();
                    if (atlas == null || atlas.pages.Count != 1)
                        throw new InvalidDataException("猫姬图集无法解析为单页。");
                    var loadedMaterial = atlas.pages[0].rendererObject?.TryCast<Material>();
                    if (loadedMaterial == null || loadedMaterial.mainTexture != texture)
                        throw new InvalidDataException($"猫姬图集页 {atlas.pages[0].name} 未绑定候选贴图 {texture.name}。");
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

            private static byte[] ReadNecoResource(string extension)
            {
                string resource = "Bubu.PresetAtlas." + NecoTarget + extension;
                using var stream = typeof(Main).Assembly.GetManifestResourceStream(resource)
                    ?? throw new FileNotFoundException(resource);
                using var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                return bytes.ToArray();
            }
        }
    }

}
