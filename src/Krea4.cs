using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 const string turbo4="KREA2 Turbo";
 const string unet4="krea2_turbo_fp8_scaled.safetensors";
 const string te4="qwen3vl_4b_fp8_scaled.safetensors";
 const string vae4="qwen_image_vae.safetensors";
 const string pose4=@"krea2\krea2_turbo_openpose_controlnet.safetensors";
 const string edit4="krea2_general_edit_v2_r128.safetensors";
 string pref4="自动",cachedPath4="",cachedFamily4="";
 static string family4(string text){
  if(Regex.IsMatch(text??"",@"krea[\s_.-]*2",RegexOptions.IgnoreCase))return "KREA2";
  if(Regex.IsMatch(text??"",@"sd[_ .-]?xl|stable.diffusion.xl|illustrious|pony.diffusion.xl",RegexOptions.IgnoreCase))return "SDXL";
  return "";
 }
 string detect4(){
  if(String.IsNullOrEmpty(modelFile))return "";
  if(cachedPath4!=modelFile){
   var m=new Model{path=modelFile};
   if(modelFile.StartsWith(home+@"\models\loras\",StringComparison.OrdinalIgnoreCase)&&File.Exists(modelFile))m.read();
   cachedFamily4=m.info.Contains("文件名推测")?"":family4(m.info);cachedPath4=modelFile;
  }
  return cachedFamily4;
 }
 bool want4(){return pref4==turbo4||(pref4=="自动"&&(detect4()=="KREA2"||detect4()==""&&family4(modelFile)=="KREA2"));}
 void compatible4(bool turbo){
  var f=detect4();
  if((turbo&&f=="SDXL")||(!turbo&&f=="KREA2"))throw new Exception("当前 LoRA 属于 "+f+"。请切换底模或更换 LoRA，未提交任务。");
  if(Regex.IsMatch(Path.GetFileName(modelFile??""),@"(?i)^krea2_(?:turbo_openpose_controlnet|(?:general|identity|lineart(?:_coarse)?)_edit.*)\."))throw new Exception("这是控制或编辑专用文件，请卸载它，改在结构控制中选择姿势或参考编辑。");
 }
 D graph4(int w,int h,int control,int steps,decimal cfg,ulong n){
  compatible4(true);
  if(control!=0&&control!=4&&control!=9)throw new Exception("不支持此 SDXL 控制方式");
  var g=new D();Action<int,string,object> add=(i,t,x)=>g[i.ToString()]=new {class_type=t,inputs=x};
  add(1,"UNETLoader",new{unet_name=unet4,weight_dtype="default"});
  add(15,"CLIPLoader",new{clip_name=te4,type="krea2",device="default"});
  add(16,"VAELoader",new{vae_name=vae4});
  int model=1;
  if(control==9){
   add(17,"LoraLoaderModelOnly",new{model=link(1),lora_name=edit4,strength_model=1.0});model=17;
  }
  if(name!=""){
   var root=Path.GetFullPath(home+@"\models\loras\");
   string file=Path.GetFullPath(string.IsNullOrEmpty(modelFile)?Path.Combine(root,name+".safetensors"):modelFile);
   if(!file.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!File.Exists(file))throw new Exception("在本地 LoRA 目录中找不到当前模型");
   add(2,"LoraLoaderModelOnly",new{model=link(model),lora_name=file.Substring(root.Length),strength_model=double.Parse(weight24(strength),invRC10)});model=2;
  }
  int pos=3,neg=4;
  if(control!=0){
   add(5,"LoadImage",new{image="ref.png"});
   add(6,"ImageScale",new{image=link(5),upscale_method="lanczos",width=w,height=h,crop="center"});
  }
  if(control==4){
   add(18,"Krea2OstrisEditModelPatch",new{model=link(model),kv_cache=true});
   add(19,"LoraLoaderModelOnly",new{model=link(18),lora_name=pose4,strength_model=.9});model=19;
   foreach(int i in new[]{3,4}){
    add(i,"TextEncodeKrea2OstrisEdit",new{clip=link(15),vae=link(16),image1=link(6),prompt=i==3?positive():negative()});
    add(i+20,"FluxKontextMultiReferenceLatentMethod",new{conditioning=link(i),reference_latents_method="index_timestep_zero"});
   }
   pos=23;neg=24;
  }else if(control==9){
   add(18,"VAEEncode",new{pixels=link(6),vae=link(16)});
   add(19,"Krea2EditModelPatch",new{model=link(model),source_latent=link(18),source_image=link(6),target_latent=link(10),vae=link(16),fit_mode="fit",ref_boost=1.0,ref_position="aligned (trained)"});model=19;
   foreach(int i in new[]{3,4})add(i,"Krea2EditGroundedEncode",new{clip=link(15),image=link(6),prompt=i==3?positive():negative(),grounding_px=768,system_prompt=""});
  }else{
   add(3,"CLIPTextEncode",new{clip=link(15),text=positive()});
   if(negative()=="")add(4,"ConditioningZeroOut",new{conditioning=link(3)});
   else add(4,"CLIPTextEncode",new{clip=link(15),text=negative()});
  }
  add(10,control==9?"EmptySD3LatentImage":"EmptyLatentImage",new{width=w,height=h,batch_size=1});
  add(11,"KSampler",new{model=link(model),positive=link(pos),negative=link(neg),latent_image=link(10),seed=n,steps=steps,cfg=cfg,sampler_name="euler",scheduler="simple",denoise=1.0});
  add(12,"VAEDecode",new{samples=link(11),vae=link(16)});
  add(13,"SaveImage",new{images=link(12),filename_prefix=adult24?"HJPrivate24/Huijing_Krea2":"Huijing_Krea2"});
  return J().Deserialize<D>(J().Serialize(g));
 }
 void testK(){
  var logs=new List<string>();
  Action<bool,string> check=(ok,msg)=>logs.Add((ok?"PASS ":"FAIL ")+msg);
  try{
   var root=AppDomain.CurrentDomain.BaseDirectory;
   custom.Text="moonlit lake";pref4=turbo4;
   var saved=exportRC();pref4="自动";importRC(J().Deserialize<string[]>(saved));
   check(want4()&&task().Contains(unet4)&&!task().Contains("waiIllustrious"),"KREA task and plan");
   check(!J().Serialize(graph4(1536,864,0,8,1,31415)).Contains("LoraLoader"),"no role");
   pref4="自动";
   foreach(var file in new[]{"krea2_furina","aigirls_krea2_v1","krea2_ellenjoe_kohya3k_r32","krea2_darkbrush","wuwa_jinhsi"}){
    modelFile=Path.Combine(home,@"models\loras",file+".safetensors");
    if(!File.Exists(modelFile))continue;
    name=file;role="test_role";strength="0.85";
    bool expected=file!="wuwa_jinhsi";
    check(want4()==expected,"family "+file);
    bool blocked=false;try{compatible4(!expected);}catch{blocked=true;}
    check(blocked==(detect4()!=""),"metadata vs filename "+file);
    if(!expected)continue;
    check(task().Contains("LoraLoaderModelOnly"),"task "+file);
    foreach(int c in new[]{0,4,9}){
     var g=graph4(1536,864,c,8,1,31415);var json=J().Serialize(g);
     check(json.Contains(file+".safetensors")&&!json.Contains("strength_clip")&&!json.Contains("CheckpointLoaderSimple"),"Krea "+c+" "+file);
     if(file=="krea2_furina")File.WriteAllText(Path.Combine(root,"krole"+c+".json"),json);
    }
   }
  }catch(Exception ex){logs.Add("FAIL "+ex);}
  File.WriteAllLines("testK.log",logs);
 }
}


