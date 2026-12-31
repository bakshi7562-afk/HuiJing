using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
partial class Studio {
 bool useColors;
 static readonly string[] edges61={"取景框","相机叠层","画面边框","四角标记","界面元素"};
 static string shade61(Color c){
  float h=c.GetHue(),l=c.GetBrightness(),s=c.GetSaturation();
  if(l<.055)return "black";
  if(l>.945)return "white";
  if(s<.14)return l<.32?"charcoal gray":l>.68?"light gray":"neutral gray";
  if(h>=200&&h<249&&l<.32)return "navy blue";
  if(h>=12&&h<45&&l<.44)return "warm brown";
  string color=h<12||h>=348?"red":h<39?"orange":h<65?"yellow":h<155?"green":h<183?"teal":h<201?"cyan":h<249?"blue":h<290?"violet":"pink";
  return (l<.31?"deep ":l>.74?"pale ":s<.35?"muted ":"")+color;
 }
 string palette61(){
  var hues=Regex.Matches(palette??"", @"#[0-9a-fA-F]{6}\b").Cast<Match>().Take(6)
   .Select(x=>shade61(ColorTranslator.FromHtml(x.Value))).ToList();
  var main=hues.GroupBy(x=>x).OrderByDescending(g=>g.Count()).Take(3).Select(g=>g.Key).ToArray();
  return main.Length==0?"":main[0]+" color palette"+(main.Length>1?", "+string.Join(" and ",main.Skip(1))+" accents":"");
 }
 static bool lower61(string k){return rx(norm(plain6(k)),@"(^| )(pantyhose|tights|leggings|stockings|thighhighs|thigh highs|knee socks|socks|shoes|boots|sandals|high heels|footwear|pants|shorts|jeans|skirt|bare feet|knees|legs|thighs|anklets)$");}
 static bool tilt61(string k){return rx(k,@"\b(head tilt|head (?:slightly |gently )?tilted|tilted head|tilting (?:the )?head)\b")&&!rx(k,@"\b(no|without|not)\b");}
 static bool contact61(string k){return rx(k,@"\b(hands?|palms?|fist|fingers|knuckles)\b")&&rx(k,@"\b(chin|cheeks?|jaw|face)\b")&&!rx(k,@"\b(no|not|without)\b");}
 static bool redundant61(string key,List<string> pool){
  switch(key){
   case "ribbon":return pool.Contains("hair ribbon");
   case "hair ornament":return pool.Contains("hair ribbon")||pool.Contains("hair flower");
   case "pantyhose":case "tights":case "stockings":case "hat":case "skirt":case "gloves":
    return pool.Any(x=>rx(x,@"^(white|black|red|blue|green|pink|brown|purple|yellow|gray|silver|gold|wide-brimmed|wide brim) "+key+"$"));
   case "focused on ahead":case "looking ahead":case "looking at viewer":return pool.Contains("looking directly at viewer");
   case "fine lines":return pool.Contains("fine linework");
   case "slight head tilt":case "head tilt":return pool.Any(x=>tilt61(x)&&rx(x,@"\b(left|right)\b"));
   default:return false;
  }
 }
 string refineNeg61(){
  if(locked19.ContainsKey("neg"))return (string)locked19["neg"];
  return negative26(string.Join(", ",split("blurry, watermark, text, duplicate objects, extra limbs").Concat(negatives14()).Concat(selected.Where(k=>edges61.Contains(k)).Select(k=>weighted(en[k])))));
 }
}
