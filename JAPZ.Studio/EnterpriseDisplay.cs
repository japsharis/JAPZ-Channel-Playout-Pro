using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 [StructLayout(LayoutKind.Sequential)] struct DisplayRect {public int Left,Top,Right,Bottom;}
 delegate bool DisplayEnum(IntPtr monitor,IntPtr dc,ref DisplayRect rect,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr clip,DisplayEnum callback,IntPtr data);
 void SelectHdmiDisplay_Click(object sender,RoutedEventArgs e){
 if(selected==null||!CanConfigure())return;
 var displays=new List<(string Label,int X,int Y)>();
 DisplayEnum callback=(IntPtr monitor,IntPtr dc,ref DisplayRect rect,IntPtr data)=>{displays.Add(($"Display {displays.Count+1} — {rect.Right-rect.Left} x {rect.Bottom-rect.Top} ({rect.Left}, {rect.Top})",rect.Left,rect.Top));return true;};
 EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,callback,IntPtr.Zero);
 if(displays.Count==0){MessageBox.Show("No displays detected.");return;}
 var panel=new StackPanel{Margin=new Thickness(20)};
 var list=new ComboBox{MinWidth=360,SelectedIndex=0};foreach(var d in displays)list.Items.Add(d.Label);list.SelectedIndex=0;
 panel.Children.Add(new TextBlock{Text="Select Windows display for HDMI programme output"});panel.Children.Add(list);
 var save=new Button{Content="APPLY HDMI DISPLAY",Margin=new Thickness(0,12,0,0)};panel.Children.Add(save);
 var w=new Window{Owner=this,Title="JAPZ | HDMI display selection",SizeToContent=SizeToContent.WidthAndHeight,Content=panel};
 save.Click+=(_,_)=>{if(!CanConfigure()||list.SelectedIndex<0)return;var d=displays[list.SelectedIndex];OutputUrl.Text=$"hdmi://local/{d.X},{d.Y}";Save_Click(sender,e);w.Close();};w.ShowDialog();
 }
}
