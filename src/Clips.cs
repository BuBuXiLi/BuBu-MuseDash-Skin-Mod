namespace Bubu {public partial class Main {private sealed record Clip(string Name,int Frames,int Columns,float Seconds); private static readonly Clip[][] Clips={
new Clip[]{new Clip("跑步",10,4,0.0533333f),new Clip("待机",17,5,0.0568627f)},
new Clip[]{new Clip("跑步",24,5,0.0555556f)},
new Clip[]{new Clip("跑步",8,3,0.0500000f)},
new Clip[]{new Clip("跑步",10,4,0.0533333f),new Clip("待机",24,5,0.0555556f)},
new Clip[]{new Clip("跑步",10,4,0.0533333f)},
new Clip[]{new Clip("跑步",10,4,0.0533333f)},
new Clip[]{new Clip("跑步",22,5,0.0484848f),new Clip("待机",18,5,0.0481481f)},
new Clip[]{new Clip("火箭猫",14,4,0.0476190f),new Clip("跑步",22,5,0.0484848f),new Clip("待机",17,5,0.0490196f)}};}}