using System;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;
using D=System.Collections.Generic.Dictionary<string,object>;

partial class Studio{
 // A direction is a post-processing choice. It must not leak into the draft,
 // the reference tag bank or prompts for the next candidate.
 static readonly string[] styles35={"原画保真","日系赛璐璐","二次元厚涂","2.5D 游戏 CG","写实材质","真人摄影","水彩绘本","自定义","沿用主界面"};
 static readonly int[] strengths35={12,19,39,26,60,54,44,36,23};
 static int strength36(int style,bool keepFace){return style==5&&!keepFace?64:strengths35[style];}
 static bool preferHands36(int style){return style==4||style==5;}
 static readonly Dictionary<int,string> brushes36=new Dictionary<int,string>{{2,"krea2_darkbrush.safetensors"},{6,"krea2_softwatercolor.safetensors"}};
 static bool available36(int id){
  return brushes36.ContainsKey(id)&&File.Exists(Path.Combine(home,"models","loras",brushes36[id]));
 }
 static int[] brushIds36(int main,IEnumerable<int[]> boxes){
  return new[]{main}.Concat(boxes.Select(x=>x[0])).Where(brushes36.ContainsKey).Distinct().OrderBy(v=>v).ToArray();
 }
 static readonly string[] info35={
  "轻微修整线条与色阶。保真区只融入 30% 细化结果，减少装饰和纹理变化。",
  "清晰线稿、分层色块，适合动画风格的角色。",
  "保留二次元五官，让头发、衣褶和体积光更有绘画感。",
  "保留动漫比例，增强发束、衣料、金属反光和接触阴影。",
  "60% 强调缎面和奶油的立体感，可能改变纹样。想多留一点原画细节，可降到 52%。",
  "实验性转绘。保留动漫脸建议 54%。允许重画五官建议 64%，可能改变相貌和道具。",
  "透明叠色、柔和边缘、纸面纹理与轻微颜料沉积。",
  "填写需要的画风和细节。原图中的动作、文字无需再次描述。",
  "沿用主界面的细化词与原降噪，可能包含之前的动作、表情和画风。"};
 static readonly string[] prompts35={
  "Match the original illustration. Keep its line weight, existing colors, texture and soft gradients. Clean only minor edge artifacts.",
  "Use clean Japanese anime linework, precise contour edges, deliberate two-tone cel shading and crisp shapes in the hair. Preserve the illustrated proportions.",
  "Hand-painted anime key art in opaque gouache. Chunky directional brush strokes follow the folds of the costume and strands of hair. Sculpt volumes with layered midtones, deep colored shadows and broken edge highlights. Painterly, tactile brushwork with a crisp silhouette.",
  "Polish the image as a dimensional 2.5D game illustration. Retain stylized anime proportions and drawn eyes. Model hair clumps, satin folds and polished metal with smooth light falloff, subtle contact shadows and coherent highlights.",
  "Render the existing surfaces as richly detailed, physically realistic materials in a high-end product photograph. Use natural fibers in cloth, satin sheen, tiny irregular surface pores, subtle roughness variation, soft contact shadows and accurate specular reflections. Retain the stylized character and object silhouettes.",
  "A live-action editorial photograph of a real adult cosplayer in a meticulously tailored costume. Natural human features, realistic skin texture, individually resolved hair strands, woven fabric and real props. Optical depth, gentle film grain, soft light falloff, subtle lens highlights. Match the original costume colors, pose and framing.",
  "A traditional soft watercolor painting on cold-pressed cotton paper. Translucent washes, soft wet-on-wet pigment blooms, visible paper grain through the pale areas, delicate granulated shadows and reserved white highlights. Loose watercolor edges, restrained fine pencil accents, luminous natural pigments."};
 static string text35(int kind,string custom,bool face,bool hands,bool bg){
  if(kind<0||kind>7)throw new InvalidDataException("请选择细化方向。");
  string emphasis=kind==7?(custom??"").Trim():prompts35[kind];
  if(emphasis==""||emphasis.Length>1000)throw new InvalidDataException("自定义方向需填写 1 至 1000 字。");
  string start=(kind==2||kind>=4)?emphasis+" Match the input composition, pose, number of objects and light direction.":
    "Refine this exact image. Keep the composition, pose, object count, camera angle and direction of light. "+emphasis;
  return start+
    (face?" Keep the original face, eyelid aperture, gaze and smile.":" Preserve the gaze and expression.")+
    (hands?" Keep the hand shapes and finger positions.":"")+(bg?" Preserve the background.":"")+" Preserve existing lettering and small ornaments.";
 }
 static bool guard36(int style){return style==2||style==4||style==5||style==6||style==7;}
 static D plan35(int style,string custom,bool face,bool hands,bool bg,bool only,List<int[]> boxes,bool useBrushes=true,bool? ornaments=null){
  if(style<0||style>8||boxes==null||boxes.Count>32)throw new InvalidDataException("区域数量或细化方向无效。");
  if(style==7)text35(style,custom,face,hands,bg);
  var layers=new D();
  foreach(var v in boxes){
   if(v==null||v.Length!=5||v[0]<-2||v[0]>6||v.Skip(1).Any(q=>q<0||q>10000)||v[1]>=v[3]||v[2]>=v[4])
    throw new InvalidDataException("请重新框选区域。");
   int id=v[0];
   if(id<0||id==style)continue;
   layers[id.ToString(invRC10)]=new D{{"detail",text35(id,"",face,hands,false)},{"noise",strength36(id,face)}};
  }
  if(layers.Count>3)throw new InvalidDataException("每张可指定最多三种额外画风。同一画风可框多处。");
  if(only&&!boxes.Any(v=>v[0]!=-2))throw new InvalidDataException("先用「主画风」或局部画风标出细化范围。");
  var selected=useBrushes?brushIds36(style,boxes).Where(available36).ToArray():new int[0];
  return new D{{"style",style},{"name",styles35[style]},{"face",face},{"hands",hands},{"background",bg},{"only",only},
    {"tune36",new D{{"recipe",1},{"brushes",selected},{"ornaments",!only&&(ornaments??guard36(style))}}},
    {"boxes",boxes.Select(v=>v.ToArray()).ToArray()},{"layers",layers},{"custom",style==7?custom.Trim():""}};
 }
 static void apply35(D job,D plan,int noise){
  if(noise<1||noise>100)throw new InvalidDataException("细化降噪超出范围。");
  int style=(int)plan["style"];
  if(style!=8){
   job["detail"]=text35(style,get(plan,"custom"),(bool)plan["face"],(bool)plan["hands"],(bool)plan["background"]);
   job["neg"]="blurry, distorted geometry, added objects, extra limbs, watermark";
  }
  job["denoise"]=noise/100m;
  job["style35"]=plan;
 }
}
