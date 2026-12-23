using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Automation;
class Dial:FrameworkElement {
 public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(double),typeof(Dial),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
 public Brush Tone=Brushes.SteelBlue;
 public void Set(double n){
 n=Math.Max(0,Math.Min(100,n));double old=(double)GetValue(ValueProperty);
 if(n==(double)GetAnimationBaseValue(ValueProperty))return;
 SetValue(ValueProperty,n);
 BeginAnimation(ValueProperty,IsLoaded&&Shell.MotionEnabled&&n>old?new DoubleAnimation(old,n,TimeSpan.FromMilliseconds(165)){FillBehavior=FillBehavior.Stop}:null);}
 protected override void OnRender(DrawingContext dc){
 var p=new Point(20,20);double v=(double)GetValue(ValueProperty);
 dc.DrawEllipse(null,new Pen(Shell.Paint("#E2E8F2"),3),p,17,17);
 var pen=new Pen(Tone,3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
 if(v>=100){dc.DrawEllipse(null,pen,p,17,17);return;}
 if(v<=0)return;double a=v*Math.PI/50;
 var g=new StreamGeometry();using(var ctx=g.Open()){ctx.BeginFigure(new Point(20,3),false,false);ctx.ArcTo(new Point(20+17*Math.Sin(a),20-17*Math.Cos(a)),new Size(17,17),0,v>50,SweepDirection.Clockwise,true,false);}dc.DrawGeometry(null,pen,g);}
}
partial class Shell{
 internal static bool? PreviewMotion=null;
 internal static bool MotionEnabled{get{return PreviewMotion??SystemParameters.ClientAreaAnimation;}}
 protected static void Reveal(FrameworkElement v,bool badge,int delay){
 if(!MotionEnabled)return;
 v.Loaded+=(o,e)=>{
 if(!MotionEnabled)return;
 var wait=TimeSpan.FromMilliseconds(delay);
 var fade=new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(190)){BeginTime=wait,FillBehavior=FillBehavior.HoldEnd};v.Opacity=0;v.BeginAnimation(OpacityProperty,fade);
 var k=new ScaleTransform();v.RenderTransformOrigin=new Point(.5,.5);v.RenderTransform=k;
 if(badge){var a=new DoubleAnimation(.68,1,TimeSpan.FromMilliseconds(320)){EasingFunction=new BackEase{Amplitude=.52,EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};k.BeginAnimation(ScaleTransform.ScaleXProperty,a);k.BeginAnimation(ScaleTransform.ScaleYProperty,a);}
 };}
 protected static void CheckMotion(){foreach(bool enabled in new[]{false,true}){PreviewMotion=enabled;var c=Confirm(48);Reveal(c,true,0);c.RaiseEvent(new RoutedEventArgs(LoadedEvent));if(c.HasAnimatedProperties!=enabled||(!enabled&&c.Opacity!=1))throw new Exception("Motion test failed");}PreviewMotion=null;}
 protected static Border Confirm(int d){var glyph=I("\uE73E","#FFFFFF",d/2);glyph.HorizontalAlignment=HorizontalAlignment.Center;var b=Box(glyph,"#09845B",d);b.Width=b.Height=d;return b;}
}
#if DOWNLOADER
partial class Downloader{
 static UIElement Cover(int n){
 var c=new Canvas{Width=136,Height=78,Clip=new RectangleGeometry(new Rect(0,0,136,78),8,8)};
 string[][] palettes={new[]{"#322752","#F99D76","#E17661","#863F57","#362443"},new[]{"#075E94","#8DE2E2","#44B8BE","#1B7089","#0E425E"},new[]{"#222152","#CF86CB","#725598","#433575","#1F2147"},new[]{"#526C8E","#FFCE95","#A77964","#526475","#263D54"}};
 var p=palettes[n%4];c.Background=new LinearGradientBrush(B(p[0]).Color,B(p[1]).Color,90);
 var sun=new Ellipse{Width=19,Height=19,Fill=B("#FFFFDC")};Canvas.SetTop(sun,15);Canvas.SetLeft(sun,n%2==0?92:31);c.Children.Add(sun);
 Action<string,string> layer=(path,color)=>c.Children.Add(new Path{Data=Geometry.Parse(path),Fill=B(color)});
 if(n%4==2){
 layer("M0,78 V36 H13 V28 H22 V47 H33 V37 H56 V25 H65 V41 H77 V14 H88 V35 H96 V45 H111 V29 H128 V38 H136 V78Z",p[2]);
 layer("M0,78 V45 H14 V54 H30 V42 H49 V58 H67 V38 H79 V61 H91 V30 H106 V46 H118 V36 H136 V78Z",p[3]);
 for(int i=0;i<32;i++){var r=new Rectangle{Width=2,Height=3,Fill=B("#FFDAB0")};Canvas.SetLeft(r,7+i*4);Canvas.SetTop(r,57-(i*7%13));c.Children.Add(r);}
 layer("M0,78 V61 L136,67 V78Z",p[4]);
 }else{
 layer("M0,48 L20,33 38,43 63,21 84,41 116,31 136,42 V78 H0Z",p[2]);
 layer(n%2==1?"M0,59 L38,48 59,53 108,22 136,39 V78 H0Z":"M0,35 L23,41 49,30 86,55 136,42 V78 H0Z",p[3]);
 if(n%4==1){layer("M0,52 L136,52 V78 H0Z","#39A7B6");layer("M18,58 L59,57 35,59Z M24,65 L46,64 33,66Z","#B5ECE0");}
 layer("M0,47 Q34,67 68,68 Q108,59 136,47 V78 H0Z",p[4]);}
 return c;}
 void Ring(Job j,Button act){
 var g=new Grid{Width=40,Height=40};j.Dial=new Dial{Tone=B(colors[j.State])};g.Children.Add(j.Dial);
 var center=I(new[]{"","\uE769","\uE768","\uE73E","\uE72C","\uE823"}[j.State],colors[j.State],15);center.HorizontalAlignment=HorizontalAlignment.Center;g.Children.Add(center);
 act.Width=act.Height=44;act.BorderBrush=act.Background=Brushes.Transparent;act.Content=g;
 if(j.State==4)act.ToolTip="Повторить загрузку";if(j.State==5)act.ToolTip="Приостановить задание";
 AutomationProperties.SetName(act,act.ToolTip.ToString());
 if(j.State==3&&j.Fresh){Reveal(center,true,0);j.Fresh=false;}
 }
}
#endif



