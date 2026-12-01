using System;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 EnterpriseAccount? enterpriseUser;
 bool ShowEnterpriseLogin(){
  var store=new EnterpriseAccountStore(directory);
  var setup=store.NeedsSetup;
  var panel=new StackPanel{Margin=new Thickness(28),Width=340};
  var user=new TextBox{Margin=new Thickness(0,6,0,14)};
  var password=new PasswordBox{Margin=new Thickness(0,6,0,14)};
  var status=new TextBlock{TextWrapping=TextWrapping.Wrap};
  var submit=new Button{Content=setup?"CREATE PRIMARY MASTER":"SIGN IN",Padding=new Thickness(12),IsDefault=true};
  var w=new Window{Title="JAPZ V5 | "+(setup?"Master setup":"Secure sign in"),SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=panel,ResizeMode=ResizeMode.NoResize};
  panel.Children.Add(new TextBlock{Text="JAPZ BROADCAST ENTERPRISE",FontSize=20,FontWeight=FontWeights.Bold});
  panel.Children.Add(new TextBlock{Text=setup?"Create your first Master account":"Sign in to your workspace",Margin=new Thickness(0,12,0,12)});
  panel.Children.Add(new TextBlock{Text="Username"});panel.Children.Add(user);
  panel.Children.Add(new TextBlock{Text=setup?"Password (minimum 12 characters)":"Password"});panel.Children.Add(password);panel.Children.Add(submit);panel.Children.Add(status);
  submit.Click+=(_,_)=>{try{if(setup)store.CreateMaster(user.Text,password.Password);enterpriseUser=store.Authenticate(user.Text,password.Password);if(enterpriseUser==null){status.Text="Invalid credentials or disabled account.";return;}w.DialogResult=true;}catch(Exception ex){status.Text=ex.Message;}};
  return w.ShowDialog()==true;
 }
}
