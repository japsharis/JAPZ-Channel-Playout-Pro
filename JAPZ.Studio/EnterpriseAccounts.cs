using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
namespace JAPZ.Studio;
internal sealed class EnterpriseAccount {
 public string Username {get;set;}="";
 public string Role {get;set;}="Operator";
 public string Salt {get;set;}="";
 public string Hash {get;set;}="";
 public bool Enabled {get;set;}=true;
 public List<string>? AllowedChannels {get;set;}
 public bool CanAccessChannel(string name)=>Role=="Master"||(Enabled&&(AllowedChannels==null||AllowedChannels.Contains(name,StringComparer.OrdinalIgnoreCase)));
 public bool? ConfigurationAccess {get;set;}
 public bool CanConfigure=>Role=="Master"||(Enabled&&(ConfigurationAccess??(Role=="Admin")));
}
internal sealed class EnterpriseAccountStore {
 readonly string path;
 readonly List<EnterpriseAccount> accounts;
 public EnterpriseAccountStore(string directory){
  path=Path.Combine(directory,"accounts.json");
  accounts=File.Exists(path)?JsonSerializer.Deserialize<List<EnterpriseAccount>>(File.ReadAllText(path))??throw new InvalidDataException("Invalid accounts"):new();
 }
 public string[] ListUsers()=>accounts.Select(a=>a.Username+" | "+a.Role+" | "+(a.Enabled?"Enabled":"Disabled")).ToArray();
 public void ResetPassword(string master,string masterPassword,string username,string newPassword){
  if(Authenticate(master,masterPassword)?.Role!="Master")throw new UnauthorizedAccessException("Master authentication required");
  if(newPassword.Length<12)throw new ArgumentException("Password must contain at least 12 characters");
  var a=accounts.FirstOrDefault(x=>string.Equals(x.Username,username.Trim(),StringComparison.OrdinalIgnoreCase))??throw new ArgumentException("Account not found");
  if(a.Role=="Master")throw new InvalidOperationException("Primary Master password cannot be reset here");
  var salt=RandomNumberGenerator.GetBytes(32);
  a.Salt=Convert.ToBase64String(salt);a.Hash=Convert.ToBase64String(Derive(newPassword,salt));Persist();
 }
 public void SetChannelAccess(string master,string password,string username,List<string>? channels){
 if(Authenticate(master,password)?.Role!="Master")throw new UnauthorizedAccessException("Master authentication required");
 var a=accounts.FirstOrDefault(x=>string.Equals(x.Username,username,StringComparison.OrdinalIgnoreCase))??throw new ArgumentException("Account not found");
 if(a.Role=="Master")throw new InvalidOperationException("Primary Master always has full access");
 a.AllowedChannels=channels;Persist();
 }
 public void SetConfigurationAccess(string master,string password,string username,bool enabled){
  if(Authenticate(master,password)?.Role!="Master")throw new UnauthorizedAccessException("Master authentication required");
  var a=accounts.FirstOrDefault(x=>string.Equals(x.Username,username.Trim(),StringComparison.OrdinalIgnoreCase))??throw new ArgumentException("Account not found");
  if(a.Role=="Master")throw new InvalidOperationException("Primary Master always has full access");
  a.ConfigurationAccess=enabled;Persist();
 }
 public void SetEnabled(string master,string password,string username,bool enabled){
  if(Authenticate(master,password)?.Role!="Master")throw new UnauthorizedAccessException("Master authentication required");
  var a=accounts.FirstOrDefault(x=>string.Equals(x.Username,username.Trim(),StringComparison.OrdinalIgnoreCase))??throw new ArgumentException("Account not found");
  if(a.Role=="Master")throw new InvalidOperationException("Primary Master cannot be disabled");
  a.Enabled=enabled;Persist();
 }
 void Persist(){Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path+".tmp",JsonSerializer.Serialize(accounts));File.Move(path+".tmp",path,true);}
 public bool NeedsSetup=>accounts.Count==0;
 public void CreateMaster(string username,string password){
  if(!NeedsSetup)throw new InvalidOperationException("Master already configured");
  Add(username,password,"Master");
 }
 void Add(string username,string password,string role){
  username=username.Trim();
  if(username.Length<3||password.Length<12||accounts.Any(a=>string.Equals(a.Username,username,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("Unique username and password of at least 12 characters required");
  var salt=RandomNumberGenerator.GetBytes(32);
  accounts.Add(new EnterpriseAccount{Username=username,Role=role,Salt=Convert.ToBase64String(salt),Hash=Convert.ToBase64String(Derive(password,salt))});
  Directory.CreateDirectory(Path.GetDirectoryName(path)!);
  File.WriteAllText(path+".tmp",JsonSerializer.Serialize(accounts));File.Move(path+".tmp",path,true);
 }
 static byte[] Derive(string password,byte[] salt)=>Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32);
 public EnterpriseAccount? Authenticate(string username,string password){
  var a=accounts.FirstOrDefault(x=>x.Enabled&&string.Equals(x.Username,username.Trim(),StringComparison.OrdinalIgnoreCase));
  return a!=null&&CryptographicOperations.FixedTimeEquals(Derive(password,Convert.FromBase64String(a.Salt)),Convert.FromBase64String(a.Hash))?a:null;
 }
 public void CreateUser(string master,string masterPassword,string username,string password,string role){
  if(Authenticate(master,masterPassword)?.Role!="Master")throw new UnauthorizedAccessException();
  if(role!="Admin"&&role!="Operator")throw new ArgumentException("Invalid role");
  Add(username,password,role);
 }
}
