using System;
using System.Windows;
using System.Windows.Controls;
namespace JAPZ.Studio;
public partial class MainWindow {
 EnterpriseAccount? enterpriseUser;
 void ManageAccounts_Click(object sender,RoutedEventArgs e){
  if(enterpriseUser?.Role!="Master"){MessageBox.Show("Master access required.");return;}
  var panel=new StackPanel{Margin=new Thickness(24),Width=380};
  var masterPassword=new PasswordBox();var username=new TextBox();var password=new PasswordBox();
  var role=new ComboBox{ItemsSource=new[]{"Admin","Operator"},SelectedIndex=0};
  var status=new TextBlock{TextWrapping=TextWrapping.Wrap};
  var create=new Button{Content="CREATE ACCOUNT",Margin=new Thickness(0,16,0,8)};
  var w=new Window{Title="JAPZ V5 | User management",Owner=this,Content=panel,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  foreach(var pair in new (string,Control)[]{("Confirm Master password",masterPassword),("New username",username),("New password (12 characters minimum)",password),("Account role",role)}){panel.Children.Add(new TextBlock{Text=pair.Item1,Margin=new Thickness(0,12,0,4)});panel.Children.Add(pair.Item2);}
  panel.Children.Add(create);
  var list=new ListBox{Height=140,ItemsSource=new EnterpriseAccountStore(directory).ListUsers()};
  panel.Children.Add(new TextBlock{Text="Existing accounts",Margin=new Thickness(0,12,0,4)});panel.Children.Add(list);
  foreach(var enabled in new[]{true,false}){
   var button=new Button{Content=enabled?"ENABLE SELECTED":"DISABLE SELECTED",Margin=new Thickness(0,4,0,0)};
   panel.Children.Add(button);button.Click+=(_,_)=>{try{if(list.SelectedItem is not string item)return;var store=new EnterpriseAccountStore(directory);store.SetEnabled(enterpriseUser.Username,masterPassword.Password,item.Split(" | ")[0],enabled);list.ItemsSource=store.ListUsers();status.Text="Account status updated.";}catch(Exception ex){status.Text=ex.Message;}};
  }
  var resetPassword=new PasswordBox{Margin=new Thickness(0,4,0,4)};
  panel.Children.Add(new TextBlock{Text="New password for selected account (12 characters minimum)"});panel.Children.Add(resetPassword);
  var reset=new Button{Content="RESET SELECTED PASSWORD"};panel.Children.Add(reset);
  reset.Click+=(_,_)=>{try{if(list.SelectedItem is not string item)return;new EnterpriseAccountStore(directory).ResetPassword(enterpriseUser.Username,masterPassword.Password,item.Split(" | ")[0],resetPassword.Password);resetPassword.Clear();masterPassword.Clear();status.Text="Password reset successfully.";}catch(Exception ex){status.Text=ex.Message;}};
  foreach(var allowed in new[]{true,false}){
   var button=new Button{Content=allowed?"ALLOW CONFIGURATION":"DENY CONFIGURATION",Margin=new Thickness(0,4,0,0)};
   panel.Children.Add(button);button.Click+=(_,_)=>{try{if(list.SelectedItem is not string item)return;new EnterpriseAccountStore(directory).SetConfigurationAccess(enterpriseUser.Username,masterPassword.Password,item.Split(" | ")[0],allowed);status.Text="Configuration privilege updated for next sign-in.";}catch(Exception ex){status.Text=ex.Message;}};
  }
  var access=new Button{Content="SET SELECTED CHANNEL ACCESS",Margin=new Thickness(0,8,0,0)};panel.Children.Add(access);
  access.Click+=(_,_)=>{try{if(list.SelectedItem is not string item)return;
  var p=new StackPanel{Margin=new Thickness(20)};var all=new CheckBox{Content="Allow all channels",IsChecked=false};p.Children.Add(all);
  var checks=new System.Collections.Generic.List<CheckBox>();foreach(var channel in profiles){var check=new CheckBox{Content=channel.Name};checks.Add(check);p.Children.Add(check);}
  var save=new Button{Content="SAVE CHANNEL ACCESS",Margin=new Thickness(0,10,0,0)};p.Children.Add(save);
  var dialog=new Window{Owner=w,Title="Channel privileges",Width=380,Height=420,Content=new ScrollViewer{Content=p}};
  save.Click+=(_,_)=>{try{var names=new System.Collections.Generic.List<string>();foreach(var check in checks)if(check.IsChecked==true)names.Add((string)check.Content);new EnterpriseAccountStore(directory).SetChannelAccess(enterpriseUser.Username,masterPassword.Password,item.Split(" | ")[0],all.IsChecked==true?null:names);status.Text="Channel privileges saved for next sign-in.";dialog.Close();}catch(Exception ex){MessageBox.Show(ex.Message);}};dialog.ShowDialog();
  }catch(Exception ex){status.Text=ex.Message;}};
  panel.Children.Add(status);
  create.Click+=(_,_)=>{try{new EnterpriseAccountStore(directory).CreateUser(enterpriseUser.Username,masterPassword.Password,username.Text,password.Password,(string)role.SelectedItem);status.Text="Account created.";list.ItemsSource=new EnterpriseAccountStore(directory).ListUsers();username.Clear();password.Clear();masterPassword.Clear();}catch(Exception ex){status.Text=ex.Message;}};
  w.ShowDialog();
 }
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
