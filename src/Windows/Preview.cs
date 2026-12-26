
using static PromptPocket.Design;
namespace PromptPocket;
static class Preview {
 static List<Item> Sample(){
   DateTime time=DateTime.Today.AddHours(16).AddMinutes(32).ToUniversalTime();
   string[] names={"Speaker front.jpg","Button detail.jpg","Voice 16-24.m4a","Bench test.mp4","Enclosure v3.zip","Wiring diagram.pdf"};
   return names.Select((n,i)=>new Item(i.ToString(),n,"",Library.KindOf(n),time.AddMinutes(-i*4),new[]{2350000,1800000,617000,18599999,5678000,680000}[i])).ToList();
 }
 public static FrameworkElement Art(string id){
  var dv=new DrawingVisual();
  using(var d=dv.RenderOpen()){
   void R(double x,double y,double w,double h,double r,string col)=>d.DrawRoundedRectangle(B(col),null,new Rect(x,y,w,h),r,r);
   void E(double x,double y,double radius,string col)=>d.DrawEllipse(B(col),null,new Point(x,y),radius,radius);
   void G(double x,double y,double w,double h,double r,string a,string b)=>d.DrawRoundedRectangle(new LinearGradientBrush(B(a).Color,B(b).Color,60),null,new Rect(x,y,w,h),r,r);
   bool close=id=="1",bench=id=="3";
   G(0,0,600,340,0,close?"#B5C0BB":bench?"#9DB2AE":"#ECE1CE",close?"#E6E7DB":bench?"#425C5B":"#CBB18F");
   if(bench){
    d.PushTransform(new RotateTransform(-15,300,170));
    R(65,25,470,300,14,"#184F49");
    for(int i=0;i<24;i++){
     int x=80+i*19;
     R(x,39,8,114,2,"#64947C");R(x,201,8,110,2,"#64947C");
     R(x,45,8,25,2,"#D9C58A");R(x,282,8,25,2,"#D9C58A");
    }
    for(int i=0;i<4;i++){
      R(105+103*i,88,68,174,6,"#1A3234");G(111+103*i,88,56,165,3,"#445251","#292E2C");
      for(int j=0;j<10;j++){R(98+103*i,97+j*16,12,6,2,"#D2C7AF");R(165+103*i,97+j*16,12,6,2,"#D2C7AF");}
    }
    d.Pop();E(300,170,47,"#DEFFFFFF");d.DrawGeometry(B(Green),null,Geometry.Parse("M289,151 L319,170 L289,189 Z"));
   }else{
    d.PushTransform(new RotateTransform(close?13:-8,300,170));if(close)d.PushTransform(new ScaleTransform(2.22,2.22,450,163));
    for(int j=20;j>0;j--)R(121-j,104+j/2,379+j*2,173+j,39,"#06232019");
    G(113,74,383,203,38,"#B8B4A4","#55554D");G(113,63,383,200,39,"#F4F0DA","#C3BFB2");
    G(119,68,369,184,33,"#FFFAE9","#DAD6CA");
    R(134,82,237,156,26,"#D7D2BE");G(134,84,237,156,26,"#364442","#141F1E");
    for(int j=0;j<18;j++)for(int i=0;i<29;i++){
      int x=142+i*8+(j%2)*3,y=93+j*8;
      if((i<2||i>26)&&(j<2||j>15))continue;
      E(x,y,2.65,"#67716B");E(x,y+0.95,2.2,"#172522");
    }
    E(428,140,45,"#C2BBAA");E(428,135,42,"#4B504B");E(428,132,39,"#192C29");E(426,129,36,"#30413C");
    R(424,96,4,13,2,"#E5E6D7");R(395,194,26,12,5,"#D39455");R(396,192,25,11,5,"#EFA666");R(435,193,25,12,6,"#B3B6A9");R(435,191,25,11,5,"#E9E5D8");E(429,222,3,"#419082");
    if(close)d.Pop();d.Pop();
   }
  }
  var bmp=new RenderTargetBitmap(600,340,96,96,PixelFormats.Pbgra32);bmp.Render(dv);
  return new Image{Source=bmp,Stretch=Stretch.UniformToFill};
 }
 static FrameworkElement Phone(List<Item> items){
  var p=Stack(false);
  var status=Row(T("  4:32",13,Ink,true),Stack(true,I("\uE701",14,Ink),I("\uE850",19,Ink).M(7,0,5))).M(1,0,1,20);p.Children.Add(status);
  p.Children.Add(Row(Stack(true,Logo(33).M(0,0,10),T("PromptPocket",20,Ink,true)),Box(T("Manage",13,Green,true),Soft,11,12)));
  p.Children.Add(Box(Row(Stack(true,I("\uE7F4",23).M(0,0,12),Stack(false,T("Windows PC",15,Ink,true),T("Connected to PC",13,Green).M(0,3))),Box(T("Sync",13,Green,true),White,10,12)),Soft,16,15).M(0,19,0,23));
  p.Children.Add(Row(T("Add to pocket",19,Ink,true),T("+  Note",14,Green,true)).M(0,0,9,14));
  FrameworkElement Tile(string kind,string label,bool primary=false){
   var tile=Box(Stack(true,I(Symbol(kind),20,primary?White:Green).M(0,0,10),T(label,15,primary?White:Ink,true)),primary?Green:White,14,14,primary?Green:Line);
   tile.Height=62;tile.Width=153;return tile;
  }
  p.Children.Add(Stack(true,Tile("Photo","Photo",true),Tile("Video","Video").M(10)));
  p.Children.Add(Stack(true,Tile("Audio","Voice note"),Tile("File","Add files").M(10)).M(0,10));
  p.Children.Add(Row(T("Recent",19,Ink,true),T("6 items",13,Muted)).M(0,25,0,11));
  foreach(var it in items.Take(4)){
   var (bg,fg)=Colors(it.Kind);
   var thumb=it.Kind=="Audio"?Box(I(Symbol(it.Kind),21,fg),bg,11,14):Box(Art(it.Id),bg,11);
   thumb.Height=thumb.Width=50;thumb.Clip=new RectangleGeometry(new Rect(0,0,50,50),11,11);
   p.Children.Add(Row(Stack(true,thumb.M(0,0,12),Stack(false,T(it.Name,14,Ink,true),T(it.Detail,12,Muted).M(0,4))),T("Sent",12,Green,true)).M(0,6,0,8));
  }
  var foot=T("Only items you add here are shared.",12,Muted);foot.HorizontalAlignment=HorizontalAlignment.Center;p.Children.Add(foot.M(0,13));
  var edge=Box(p,Paper,34,19);edge.Width=354;edge.Height=753;
  return Box(edge,Ink,41,7);
 }
 public static void Render(string path){
  var items=Sample();
  var desk=new Desk(false,items);
  var panel=(FrameworkElement)desk.Content;
  desk.Content=null;
  panel.Width=1050;panel.Height=698;
  panel.SetValue(Panel.BackgroundProperty,B(Paper));panel.Clip=new RectangleGeometry(new Rect(0,0,1050,698),16,16);
  var composite=new Canvas{Width=1540,Height=880,Background=B("#E6ECE7")};
  void Place(FrameworkElement v,double x,double y){Canvas.SetLeft(v,x);Canvas.SetTop(v,y);composite.Children.Add(v);}
  void Shadow(double x,double y,double w,double h,double r){
   for(int i=15;i>0;i--){var s=Box(null,"#02233D36",r+i,0);s.Width=w+2*i;s.Height=h+2*i;Place(s,x-i,y+7-i*.42);}
  }
  Shadow(40,104,1050,698,16);Shadow(1132,68,368,767,41);
  Place(T("WINDOWS    /    INBOX",14,Green,true),42,66);
  Place(T("ANDROID    /    CAPTURE",14,Green,true),1140,33);
  Place(panel,40,104);Place(Phone(items),1132,68);
  for(int i=0;i<3;i++){composite.Measure(new Size(1540,880));composite.Arrange(new Rect(0,0,1540,880));composite.UpdateLayout();}
  var bmp=new RenderTargetBitmap(2310,1320,144,144,PixelFormats.Pbgra32);bmp.Render(composite);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
  using var file=File.Create(path);enc.Save(file);
 }
}

