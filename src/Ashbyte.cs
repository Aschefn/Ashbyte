using System;using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;
using System.ServiceProcess;
using System.Runtime.InteropServices;
using B=System.Windows.Controls.Button;
[assembly: System.Reflection.AssemblyProduct("Ashbyte")]
[assembly: System.Reflection.AssemblyTitle("Ashbyte")]
[assembly: System.Reflection.AssemblyCompany("Asche")]
[assembly: System.Reflection.AssemblyVersion(Branding.Release + ".0")]
[assembly: System.Reflection.AssemblyInformationalVersion(Branding.Release)]
class Ashbyte:Window{
static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Branding.StorageId);
static string exe=Path.Combine(home,Branding.StorageId+".exe"), link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),Branding.StorageId+".lnk");

static bool en,dark,accepted,simulateFailure;
static string L(string de,string english){return Branding.Text(en?english:de);}
static string pref{get{return Path.Combine(home,"settings.ini");}}
static bool autoCheck=true;
static string PrefText(){return (en?"en":"de")+"\nmode="+(dark?"dark":"light")+"\nupdates="+(autoCheck?"on":"off")+"\ngithub="+(githubCheck?"on":"off")+"\nstyle="+styles[styleIndex];}
static void ReadPrefs(string data){
var lines=data.Replace("\r","").Split('\n');
en=lines[0].StartsWith("en");dark=!lines.Contains("mode=light");autoCheck=!lines.Contains("updates=off");githubCheck=!lines.Contains("github=off");styleIndex=Math.Max(0,Array.FindIndex(styles,x=>lines.Contains("style="+x)));}
static void SavePrefs(){File.WriteAllText(pref,PrefText());}
static void LoadPrefs(){ReadPrefs(File.Exists(pref)?File.ReadAllText(pref):System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);}
B gear,updateLink;

bool scanning,closed;
string scanError="",updateReport="";
DateTime checkedAt;
class Upgrade {public string Name,Id,Old,New;}
List<Upgrade> pending=new List<Upgrade>();
int skipped;
static bool IsSelf(string title,string id){
    return System.Text.RegularExpressions.Regex.IsMatch(title+" "+id,@"(?i)(?:^|[\s._-])(?:Ashbyte)(?=$|[\s._-]|\d)");
}
static bool ValidId(string id){
    return !String.IsNullOrEmpty(id)&&System.Text.RegularExpressions.Regex.IsMatch(id,@"^[A-Za-z0-9][A-Za-z0-9_.+\-]*$")&&!id.Contains("...")&&!IsSelf("",id);
}
static List<Upgrade> ParseUpdates(string output,int code,out int omitted){
    omitted=0;
    var list=new List<Upgrade>();
    string plain=System.Text.RegularExpressions.Regex.Replace(output,@"\x1b\[[0-9;?]*[ -/]*[@-~]","").Replace("\r","\n").Trim();
    bool none=System.Text.RegularExpressions.Regex.IsMatch(plain,@"(?i)no available upgrade|no applicable upgrade|no installed package found|kein installiertes Paket|kein(?:e|en)? (?:verfügbares?|anwendbares?|passendes?) (?:Update|Upgrade|Aktualisierung)|keine verfügbaren (Updates|Aktualisierungen|Upgrades)");
    if(code==unchecked((int)0x8A15002B)||code==unchecked((int)0x8A150014)&&none)return list;
    if(code!=0)throw new Exception("WinGet 0x"+code.ToString("X8")+"  "+plain.Substring(Math.Max(0,plain.Length-210)));
    var lines=plain.Split('\n');
    bool table=false;int excluded=0;
    for(int i=1;i<lines.Length;i++){
        if(!System.Text.RegularExpressions.Regex.IsMatch(lines[i].Trim(),@"^-{8,}$"))continue;
        int h=i-1;while(h>=0&&String.IsNullOrWhiteSpace(lines[h]))h--;
        if(h<0)continue;
        string header=lines[h];
        var id=System.Text.RegularExpressions.Regex.Match(header,@"(?i)\bId\b");
        if(!id.Success||id.Index==0)continue;
        var cols=System.Text.RegularExpressions.Regex.Matches(header.Substring(id.Index),@"\S+");
        if(cols.Count<3)continue;
        int pos=id.Index,ver=pos+cols[1].Index,next=pos+cols[2].Index;
        table=true;
        for(int j=i+1;j<lines.Length;j++){
            string row=lines[j].TrimEnd();
            if(row.Length==0)continue;
            if(row.StartsWith("----")||System.Text.RegularExpressions.Regex.IsMatch(row,@"^\d+\s+(?:upgrades?|updates?|Aktualisierungen?)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase))break;
            string key="",name="",before="",after="";
            if(row.Length>next&&row[pos-1]==' '&&row[ver-1]==' '&&row[next-1]==' '){
                key=row.Substring(pos,ver-pos).Trim();name=row.Substring(0,pos).Trim();
                before=row.Substring(ver,next-ver).Trim();after=row.Substring(next).Trim();
                if(cols.Count>3&&row.Length>pos+cols[3].Index)after=row.Substring(next,pos+cols[3].Index-next).Trim();
            }else{
                var m=System.Text.RegularExpressions.Regex.Match(row,@"^(.+?)\s+([\w+\-]+(?:\.[\w+\-]+)+)\s+(\S+)\s+(\S+)(?:\s+winget)?$");
                if(!m.Success){if(row.Length>pos&&row.Contains("  "))omitted++;continue;}
                name=m.Groups[1].Value.Trim();key=m.Groups[2].Value;before=m.Groups[3].Value;after=m.Groups[4].Value;
            }
            if(IsSelf(name,key)){excluded++;continue;}
            if(!ValidId(key)||name==""||before==""||after==""||after.Equals("winget",StringComparison.OrdinalIgnoreCase)){omitted++;continue;}
            if(before==after){excluded++;continue;}
            if(!list.Any(v=>String.Equals(v.Id,key,StringComparison.OrdinalIgnoreCase)))list.Add(new Upgrade{Name=name,Id=key,Old=before,New=after});
        }
        break;
    }
    if(!none&&(!table||list.Count==0&&omitted==0&&excluded==0))throw new Exception(L("WinGet-Ausgabe nicht lesbar.","Unrecognized WinGet output."));
    return list;
}
static string FindWing(){
    string alias=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
    if(File.Exists(alias))return alias;
    foreach(var entry in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
        string dir=entry.Trim().Trim('"');
        if(!Path.IsPathRooted(dir)||!dir.TrimEnd('\\').EndsWith(@"\Microsoft\WindowsApps",StringComparison.OrdinalIgnoreCase))continue;
        string path=Path.Combine(dir,"winget.exe");if(File.Exists(path))return path;
    }
    return alias;
}
static List<Upgrade> QueryUpdates(out int omitted){
    string args=" --source winget --disable-interactivity";
    try{return ReadWinGet(wing,"list --upgrade-available"+args,out omitted);}
    catch(System.ComponentModel.Win32Exception e){throw new Exception(L("WinGet konnte nicht gestartet werden. Prüfe App Installer und den App-Ausführungsalias winget.exe. ","WinGet failed to start. Check App Installer and the winget.exe app execution alias. ")+e.Message);}
    catch(System.TimeoutException){throw;}
    catch(Exception first){
        try{return ReadWinGet(wing,"upgrade"+args,out omitted);}
        catch(Exception second){throw new Exception(first.Message==second.Message?first.Message:first.Message+"\n"+second.Message);}
    }
}
static List<Upgrade> ReadWinGet(string program,string args,out int omitted){
    var start=new ProcessStartInfo(program,args){
        UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
        StandardOutputEncoding=System.Text.Encoding.UTF8,StandardErrorEncoding=System.Text.Encoding.UTF8,
        WorkingDirectory=Environment.SystemDirectory};
    using(var p=Process.Start(start)){
        p.StandardInput.Close();
        var read=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();
        if(!p.WaitForExit(90000)){try{p.Kill();}catch{}throw new System.TimeoutException(L("Zeitüberschreitung","Timed out"));}
        return ParseUpdates(read.Result+"\n"+err.Result,p.ExitCode,out omitted);
    }
}
async void Scan(){
    if(scanning||busy||closed||test)return;
    scanning=true;scanError="";int omitted=0;pending.Clear();skipped=0;RefreshUpdates();
    try{pending=await System.Threading.Tasks.Task.Run(()=>QueryUpdates(out omitted));skipped=omitted;}
    catch(Exception ex){scanError=ex.Message;}
    finally{scanning=false;checkedAt=DateTime.Now;if(!closed)RefreshUpdates();}
}
string ScanStatus(){
    if(scanning)return L("Suche nach Updates …","Checking for updates…");
    if(scanError!="")return L("Update-Suche fehlgeschlagen","Update check failed");
    if(checkedAt==default(DateTime))return L("WinGet-Updates","WinGet updates");
    if(pending.Count==0)return skipped>0?L("Unvollständige Liste","Incomplete list"):L("Keine Updates gefunden","No updates found");
    return pending.Count+(pending.Count==1?L(" Update verfügbar"," update available"):L(" Updates verfügbar"," updates available"));
}
void RefreshUpdates(){
    if(current==4&&updateLink!=null){
        updateLink.Content=scanning?ScanStatus():L("WinGet-Updates","WinGet updates")+(pending.Count==0?"":" ("+pending.Count+")");
        updateLink.Background=C("E6ECF5");updateLink.Foreground=C("213953");
    }
    if(!busy&&current==9)Page(9);
}
void SoftwareTabs(bool updates){
    var line=new WrapPanel{Margin=new Thickness(0,0,0,6)};
    line.Children.Add(Btn(L("Programme","Apps"),()=>Page(4),!updates));
    updateLink=Btn(L("WinGet-Updates","WinGet updates")+(updates||pending.Count==0?"":" ("+pending.Count+")"),()=>{Page(9);if(!scanning&&checkedAt==default(DateTime))Scan();},updates);
    line.Children.Add(updateLink);
    if(!updates){
        var refresh=Btn(L("Jetzt prüfen","Check now"),()=>{Page(9);Scan();});
        line.Children.Add(refresh);
    }
    body.Children.Add(line);
}

async void RunUpdates(Upgrade[] jobs){
    if(busy||scanning||jobs.Length==0||jobs.Any(x=>!pending.Contains(x)||IsSelf(x.Name,x.Id)||!ValidId(x.Id)))return;
    Page(9);busy=true;stop=false;updateReport="";
    var progress=T("",15);var cancel=Btn(L("Nach diesem Paket stoppen","Stop after this package"),()=>stop=true);
    body.Children.Clear();body.Children.Add(T(L("Software aktualisieren","Updating apps"),25));body.Children.Add(progress);body.Children.Add(cancel);
    try{
        int index=0;
        foreach(var job in jobs){
            if(stop)break;
            progress.Text=(++index)+" / "+jobs.Length+"    "+job.Name;
            int result=test?Launch(job.Id,true):await System.Threading.Tasks.Task.Run(()=>Launch(job.Id,true));
            if(result==0)pending.Remove(job);
            updateReport+=job.Name+"   "+(result==0?L("Aktualisiert","Updated"):L("Nicht aktualisiert","Not updated")+" (0x"+result.ToString("X8")+")")+"\n";
        }
    }catch(Exception e){updateReport+=e.Message;}
    finally{busy=false;Page(9);Scan();}
}
void Updates(){
    var retry=Btn(L("Jetzt prüfen","Check now"),Scan);retry.IsEnabled=!scanning;
    var run=Btn(L("Alle aktualisieren","Update all"),()=>RunUpdates(pending.ToArray()),true);run.IsEnabled=pending.Count>0&&!scanning;run.Opacity=run.IsEnabled?1:.45;
    Row(ScanStatus(),checkedAt==default(DateTime)?"":L("Zuletzt geprüft um ","Last checked at ")+checkedAt.ToString("T"),retry,run);
    if(scanError!=""){Row("WinGet",scanError);Tool("App Installer",L("WinGet installieren oder aktualisieren","Install or update WinGet"),"ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1");}
    if(skipped>0)Row(L("Unvollständige Liste","Incomplete list"),skipped+L(" Einträge konnten nicht sicher zugeordnet werden."," entries could not be matched reliably."));
    foreach(var item in pending){var job=item;Row(job.Name,job.Id+"   ·   "+job.Old+" → "+job.New,Btn(L("Aktualisieren","Update"),()=>RunUpdates(new[]{job})));}
    if(updateReport!="")Row(L("Letzter Durchlauf","Last run"),updateReport);
}
ComboBox Pick(string[] options,int selected,Action<int> change){
    var cb=new ComboBox{ItemsSource=options,SelectedIndex=selected,Width=165,Padding=new Thickness(10,6,6,6)};
    StylePicker(cb);cb.SelectionChanged+=(o,e)=>{if(current!=8||cb.SelectedIndex<0||!cb.IsLoaded)return;try{change(cb.SelectedIndex);}catch(Exception ex){Info(ex.Message);}};
    return cb;
}
void Settings(){
    Label(L("Darstellung","Appearance"));
    Row(L("Design","Theme"),L("Gilt für Fenster und Titelleiste.","Applies to the window and title bar."),Pick(new[]{L("Dunkel","Dark"),L("Hell","Light")},dark?0:1,i=>{if((i==0)!=dark)Switch(false);}));
    StyleRow();Row(L("Sprache","Language"),L("Wird sofort übernommen.","Applies immediately."),Pick(new[]{"Deutsch","English"},en?1:0,i=>{if((i==1)!=en)Switch(true);}));
    Label(L("Aktualisierungen","Updates"));
    Row(L("WinGet beim Start prüfen","Check for updates at startup"),L("Ergebnisse für installierte Programme erscheinen unter Software. Ashbyte ist ausgeschlossen.","Results for installed apps appear under Software. Ashbyte is excluded."),Pick(new[]{L("Ein","On"),L("Aus","Off")},autoCheck?0:1,i=>{autoCheck=i==0;SavePrefs();}));

    Row(L("Ashbyte-Updates","Ashbyte updates"),L("Beim Start auf GitHub nach neuen Versionen suchen.","Check GitHub for new releases at startup."),Pick(new[]{L("Ein","On"),L("Aus","Off")},githubCheck?0:1,i=>{githubCheck=i==0;SavePrefs();ShowRelease();CheckRelease();}));
    Label("Release Notes");
    Row(Branding.Version,L("• Kategorien unter Optimieren auf- und zuklappen\n• Optionen nach Namen und Erklärung durchsuchen\n• Hinweis auf neue Ashbyte-Versionen bei GitHub","• Expand and collapse tweak categories\n• Search tweak names and descriptions\n• Get notified of new Ashbyte releases on GitHub"));
    Label(L("Über","About"));Row(Branding.Name,Branding.Version+"   ·   © "+Branding.Author);
}

const int DarkFrame=20, CaptionColor=35, CaptionText=36;
[DllImport("dwmapi.dll")]
static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
[DllImport("dwmapi.dll")]
static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int value,int size);
static void AttachFrame(Window window){
    window.SourceInitialized+=(o,e)=>UpdateFrame(window);
}
static void UpdateFrame(Window window){
    var hwnd=new System.Windows.Interop.WindowInteropHelper(window).Handle;
    if(hwnd==IntPtr.Zero||SystemParameters.HighContrast)return;
    int mode=dark?1:0;
    int background=FrameColor("F6F7F9");
    int foreground=FrameColor("202732");
    if(DwmSetWindowAttribute(hwnd,DarkFrame,ref mode,4)!=0)
        DwmSetWindowAttribute(hwnd,19,ref mode,4);
    int bgResult=DwmSetWindowAttribute(hwnd,CaptionColor,ref background,4);
    int fgResult=DwmSetWindowAttribute(hwnd,CaptionText,ref foreground,4);
    if(test)File.AppendAllText("caption-set.txt",string.Format("{0} {1} {2:X8} {3:X8} {4:X8} {5:X8}\n",window.Title,dark,bgResult,fgResult,background,foreground));
}
static void CheckFrame(Window window,bool expectedDark){
    var hwnd=new System.Windows.Interop.WindowInteropHelper(window).Handle;
    int bg,fg;
    int r1=DwmGetWindowAttribute(hwnd,CaptionColor,out bg,4);
    int r2=DwmGetWindowAttribute(hwnd,CaptionText,out fg,4);
    File.AppendAllText("frame-test.txt",string.Format("{0} {1} {2:X8} {3:X8} {4:X8} {5:X8}\n",window.Title,expectedDark,r1,r2,bg,fg));
    if(!SystemParameters.HighContrast&&r1==0&&r2==0&&(bg!=(FrameColor("F6F7F9"))||fg!=(FrameColor("202732"))))throw new Exception("Title bar mismatch");
}
static Window Dialog(string title,int width){
var dialog=new Window{Icon=Branding.AppIcon,Title=title,Width=width,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,Background=C("F6F7F9"),FontFamily=new FontFamily("Segoe UI"),FontSize=14};AttachFrame(dialog);return dialog;}
static bool Consent(){
var w=Dialog(Branding.Name,515);var panel=new StackPanel{Margin=new Thickness(26)};var surface=new Border{Child=panel,Background=w.Background};w.Content=surface;
Action draw=null;draw=()=>{
panel.Children.Clear();var top=new DockPanel();var lang=Btn(en?"Deutsch":"English",()=>{en=!en;draw();});DockPanel.SetDock(lang,Dock.Right);top.Children.Add(lang);top.Children.Add(T(L("Hinweis zur Nutzung","Before you continue"),19));panel.Children.Add(top);
panel.Children.Add(new Border{Height=10});
panel.Children.Add(T(L("Beim Optimieren setzt Ashbyte das Sicherungsintervall vorübergehend auf null. Ashbyte aktiviert bei Bedarf dauerhaft den Computerschutz für das Windows-Laufwerk. Ashbyte kann Windows-Einstellungen ändern, Apps entfernen und Reparaturen starten. Dabei können Daten verloren gehen oder Programme ausfallen. Sichere wichtige Dateien separat. Ein Wiederherstellungspunkt ist keine vollständige Datensicherung.","For tweaks, Ashbyte temporarily sets the restore interval to zero. Ashbyte enables System Protection on the Windows drive when needed and leaves it enabled. Ashbyte can change Windows settings, remove apps and run repairs. Data loss or application failures are possible. Back up important files separately. A restore point is not a full backup.")));
panel.Children.Add(T(L("Die Nutzung erfolgt auf eigene Verantwortung. Soweit gesetzlich zulässig, übernimmt Asche keine Haftung für Schäden durch die Nutzung von Ashbyte. Zwingende gesetzliche Ansprüche bleiben unberührt.","Use Ashbyte at your own risk. To the extent permitted by law, Asche accepts no liability for damage arising from its use. Mandatory statutory rights remain unaffected.")));
var check=new CheckBox{Content=L("Ich habe den Hinweis gelesen und bin einverstanden.","I have read and agree to these terms."),Foreground=C("202732"),Margin=new Thickness(0,20,0,18)};
panel.Children.Add(check);var buttons=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Orientation=Orientation.Horizontal};
var ok=Btn("OK",()=>{if(check.IsChecked==true)w.DialogResult=true;},true);ok.IsEnabled=false;ok.Opacity=.4;
check.Click+=(o,e)=>{ok.IsEnabled=check.IsChecked==true;ok.Opacity=ok.IsEnabled?1:.4;};
buttons.Children.Add(Btn(L("Abbrechen","Cancel"),()=>w.DialogResult=false));buttons.Children.Add(ok);panel.Children.Add(buttons);};
draw();if(test){w.Opacity=0;w.ShowInTaskbar=false;w.Show();w.UpdateLayout();CheckFrame(w,dark);var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)surface.ActualWidth,(int)surface.ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(surface);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var f=File.Create("Notice.png"))enc.Save(f);w.Close();var check=(CheckBox)panel.Children[4];var ok=(B)((StackPanel)panel.Children[5]).Children[1];if(ok.IsEnabled)throw new Exception("Consent");check.IsChecked=true;check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));return ok.IsEnabled;}
return w.ShowDialog()==true;}
static TextBlock protection;
static string last="";
static bool Protect(bool optimization=false){
if(!accepted)return false;
if(test)return !simulateFailure;
string tag="Ashbyte-"+Guid.NewGuid().ToString("N");
var w=Dialog(Branding.Name,480);var box=new StackPanel{Margin=new Thickness(26)};w.Content=box;
box.Children.Add(T(L("Wiederherstellungspunkt","Restore point"),21));
box.Children.Add(T(L("Ashbyte erstellt und prüft einen Wiederherstellungspunkt. Bitte bestätige die Windows-Abfrage.","Ashbyte enables System Protection if needed and automatically creates a restore point. Please approve the Windows prompt.")));
box.Children.Add(new ProgressBar{IsIndeterminate=true,Height=5,Margin=new Thickness(0,16,0,6)});
bool finished=false,ok=false;string why="";
w.Closing+=(o,e)=>e.Cancel=!finished;
w.ContentRendered+=async(o,e)=>{
try{
string code=optimization?@"$ErrorActionPreference='Stop'
$tag='"+tag+@"'
function OpenFrequency {
    return [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore',$true)
}
function ReadPoints {
    Get-CimInstance -Namespace root/default -ClassName SystemRestore -ErrorAction Stop
}
function MakePoint {
    $reply=Invoke-CimMethod -Namespace root/default -ClassName SystemRestore -MethodName CreateRestorePoint -Arguments @{Description=$tag;RestorePointType=[uint32]12;EventType=[uint32]100} -ErrorAction Stop
    if($null -eq $reply.ReturnValue -or $reply.ReturnValue -ne 0){throw 'CreateRestorePoint'}
}
function ProtectDrive {
    Enable-ComputerRestore -Drive ($env:SystemDrive + '\') -ErrorAction Stop | Out-Null
}
function InvokeAshbyteBackup {
    $name='SystemRestorePointCreationFrequency'
    $previous=@()
    try {$previous=@(ReadPoints)} catch {}
    if($previous.Count -eq 0){try{ProtectDrive}catch{}}
    $key=OpenFrequency
    if($null -eq $key){return 7}
    $changed=$false
    $state=6
    try {
        $old=$key.GetValue($name,$null)
        if($null -ne $old -and $key.GetValueKind($name) -ne [Microsoft.Win32.RegistryValueKind]::DWord){return 7}
        if($null -eq $old -or $old -ne 0){
            $key.SetValue($name,0,[Microsoft.Win32.RegistryValueKind]::DWord)
            $changed=$true
        }
        try {MakePoint;$state=0} catch {$state=6}
    } finally {
        try {
            if($changed){
                if($key.GetValue($name,$null) -ne 0){throw 'Frequency changed'}
                if($null -eq $old){$key.DeleteValue($name,$false)}
                else{$key.SetValue($name,$old,[Microsoft.Win32.RegistryValueKind]::DWord)}
                if($key.GetValue($name,$null) -ne $old){throw 'Frequency not restored'}
            }
        } catch {$state=8} finally {$key.Close()}
    }
    if($state -ne 0){return $state}
    $seen=@($previous | ForEach-Object {$_.SequenceNumber})
    for($i=0;$i -lt 20;$i++){
        try {
            $fresh=@(ReadPoints | Where-Object {$_.Description -eq $tag -and $_.SequenceNumber -gt 0 -and $seen -notcontains $_.SequenceNumber})
            if($fresh.Count -gt 0){return 42}
        } catch {}
        Start-Sleep -Seconds 1
    }
    return 5
}
$lock=New-Object System.Threading.Mutex($false,'Global\AshbyteRestorePointJob')
$held=$false
try {
    try {$held=$lock.WaitOne(0)}catch [System.Threading.AbandonedMutexException]{$held=$true}
    if(!$held){$result=9}else{$result=InvokeAshbyteBackup}
} catch {$result=7} finally {if($held){$lock.ReleaseMutex()};$lock.Dispose()}
exit $result
":@"$ErrorActionPreference='Stop'
$tag='"+tag+@"'
function ConfirmAshbytePoint {
    for ($i=0; $i -lt 6; $i++) {
        $points=@(Get-ComputerRestorePoint -ErrorAction Stop)
        if ($points | Where-Object { $_.Description -eq $tag }) { return $true }
        if ($i -lt 5) { Start-Sleep -Seconds 1 }
    }
    return $false
}
function NewAshbytePoint {
    $notices=$null
    Checkpoint-Computer -Description $tag -RestorePointType MODIFY_SETTINGS -WarningAction SilentlyContinue -WarningVariable notices -ErrorAction Stop | Out-Null
    if (ConfirmAshbytePoint) { return 0 }
    if ($notices) { return 3 }
    return 5
}
try {
    $existing=@(Get-ComputerRestorePoint -ErrorAction Stop)
    if ($existing.Count -gt 0) {
        $result=NewAshbytePoint
        exit $result
    }
} catch {}
try {
    Enable-ComputerRestore -Drive ($env:SystemDrive + '\') -ErrorAction Stop | Out-Null
} catch {
    try { if ((NewAshbytePoint) -eq 0) { exit 0 } } catch {}
    exit 4
}
try {
    $result=NewAshbytePoint
    exit $result
} catch { exit 6 }
";var start=new ProcessStartInfo(PS,"-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(code))){UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory,WindowStyle=ProcessWindowStyle.Hidden};
using(var proc=Process.Start(start)){await System.Threading.Tasks.Task.Run(()=>proc.WaitForExit());ok=proc.ExitCode==(optimization?42:0);if(!ok)switch(proc.ExitCode){
case 7:why=L("Zugriff auf den Computerschutz fehlgeschlagen.","System Protection access failed.");break;case 8:why=L("Das vorherige Intervall konnte nicht wiederhergestellt werden. Bitte SystemRestorePointCreationFrequency prüfen.","The previous interval could not be restored. Check SystemRestorePointCreationFrequency.");break;case 9:why=L("Eine Sicherung läuft bereits.","A backup is already running.");break;case 3:why=L("Windows hat eine Warnung gemeldet. Weitere Punkte können innerhalb von 24 Stunden gesperrt sein.","Windows issued a warning. Additional points may be blocked within 24 hours.");break;
case 4:why=L("Windows ließ die automatische Aktivierung des Computerschutzes nicht zu.","Windows did not allow automatic activation of System Protection.");break;
case 5:why=L("Der neue Punkt ist in Windows nicht sichtbar. Bitte später erneut versuchen.","The new point is not visible in Windows. Try again later.");break;
default:why=L("Windows konnte den Punkt nicht erstellen oder prüfen. Code ","Windows could not create or verify the point. Code ")+proc.ExitCode;break;}}}
catch(Exception ex){why=ex.Message;}
finished=true;w.Close();};
w.ShowDialog();
last=ok?DateTime.Now.ToString("g"):"!";
if(protection!=null)protection.Text=State();
if(ok&&optimization)return true;Info(ok?L("Neuer Wiederherstellungspunkt bestätigt. Die Aktion wird jetzt ausgeführt.","New restore point verified. Proceeding with the action.")+"\n"+tag:
L("Aktion gestoppt. Kein neuer Wiederherstellungspunkt bestätigt.","Action blocked. No new restore point verified.")+"\n"+why);return ok;}
static string State(){return last=="!"?L("Kein neuer Punkt · Aktion gestoppt","No new point · action blocked"):last==""?L("Automatischer Wiederherstellungspunkt","Automatic restore point"):L("Letzter Punkt · ","Last point · ")+last;}
int current;
void Switch(bool language){
if(busy)return;
if(language)en=!en;else dark=!dark;Rebuild();}void Rebuild(){int page=current;
SavePrefs();tabs.Clear();nav.Children.Clear();scroll.Content=null;body=new StackPanel();scroll=new ScrollViewer();nav=new StackPanel();Build();Page(page);}
static readonly string[] styles={"Azure","Nordlicht","Amethyst","Terrakotta","Graphit","Kirschblüte"};
static int styleIndex;
// window, rail, card, button, selected, rule, primary, accent, body, secondary
static readonly string[][] palettes=new[]{
"F6F7F9 E9EDF2 FFFFFF E6ECF5 CFDEF7 C7D3E5 2158AF 174B95 202732 526178".Split(' '),
"16191E 1C2026 22262D 303743 233B59 40546C 3168BC 97C4FF EEF2F7 BBC5D2".Split(' '),
"F1F8F6 E1F0EB FFFFFF DCEFE8 BDE7D9 BAD8CF 006A53 00664F 112F2B 43625A".Split(' '),
"0E1C1D 132728 193031 254142 194E46 35615B 096B58 72E3BD E5F8F2 A7C9C1".Split(' '),
"F8F6FE EFEAFA FFFFFF EDE6FA DFD1FB D4C8EB 6842B8 5E389F 2F2343 64577A".Split(' '),
"191624 211D30 2A253C 3A3351 44336C 574A77 704AB9 C7AEFF F5F0FF C8BFDF".Split(' '),
"FCF7F2 F5EAE1 FFFFFF F9E7D7 F7D2B6 E7C8AD A4431F 913B19 38241B 755747".Split(' '),
"211A18 2B201C 352823 47362E 603622 75503B A34A22 FFAB78 FFF4ED D9BDAF".Split(' '),
"F6F6F6 E9E9E9 FFFFFF EAEAEA D5D5D5 C9C9C9 383838 303030 1C1C1C 545454".Split(' '),
"111111 191919 232323 303030 393939 505050 545454 D9D9D9 F6F6F6 BDBDBD".Split(' '),
"FFF6FA F8E7F0 FFFFFF F7E3ED F6CFE0 E9C3D7 A42C61 982654 3B2030 765366".Split(' '),
"23151E 2E1C28 392332 4B2D41 602D49 75435E A83268 FFA6CE FFF2F8 DDB8CC".Split(' ')};
static string[] StyleNames(){return en?new[]{"Azure","Aurora","Amethyst","Terracotta","Graphite","Cherry Blossom"}:styles;}
static string Shade(string c){
    int slot;
    switch(c){
    case "F6F7F9":slot=0;break;
    case "E9EDF2":slot=1;break;
    case "FFFFFF":slot=2;break;
    case "E6ECF5":slot=3;break;
    case "CFDEF7":case "E2EBFA":slot=4;break;
    case "C7CDD4":case "DFE3EA":case "CAD6E9":slot=5;break;
    case "2158AF":slot=6;break;
    case "2554A4":case "154899":slot=7;break;
    case "58657A":case "57677D":case "586579":case "455A72":slot=9;break;
    default:slot=8;break;}
    return palettes[2*styleIndex+(dark?1:0)][slot];
}
static int FrameColor(string key){
    var v=((SolidColorBrush)C(key)).Color;return v.R|(v.G<<8)|(v.B<<16);
}
class StyleChoice {public string Name{get;set;} public Brush Ink{get;set;}public override string ToString(){return Name;}}
ComboBox stylePicker;
void StyleRow(){
    stylePicker=Pick(StyleNames(),styleIndex,i=>{if(i!=styleIndex){styleIndex=i;Rebuild();}});
    stylePicker.ItemsSource=StyleNames().Select((s,i)=>new StyleChoice{Name=s,Ink=(Brush)new BrushConverter().ConvertFromString("#"+palettes[2*i+(dark?1:0)][7])}).ToArray();
    stylePicker.SelectedIndex=styleIndex;
    stylePicker.ItemTemplate=(DataTemplate)XamlReader.Parse(@"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><StackPanel Orientation='Horizontal'><Ellipse Width='12' Height='12' Fill='{Binding Ink}' Margin='0,0,9,0'/><TextBlock Text='{Binding Name}'/></StackPanel></DataTemplate>");
    Row(L("Farbstil","Color style"),L("Passt Fenster, Menüs und Akzentfarben an.","Changes window, menu and accent colors."),stylePicker);
}
static void StylePicker(ComboBox cb){
    cb.Foreground=C("202732");cb.Background=C("E6ECF5");cb.BorderBrush=C("DFE3EA");
    cb.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>
<Grid><ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'>
<ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='6'/></ControlTemplate></ToggleButton.Template></ToggleButton>
<ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='12,8,30,8' VerticalAlignment='Center'/>
<TextBlock IsHitTestVisible='False' Text='&#xE70D;' FontFamily='Segoe MDL2 Assets' FontSize='12' VerticalAlignment='Center' HorizontalAlignment='Right' Margin='0,0,12,0'/>
<Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'><Border MinWidth='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' BorderThickness='1' BorderBrush='{TemplateBinding BorderBrush}' Background='{TemplateBinding Background}' CornerRadius='6' Padding='4'><ScrollViewer MaxHeight='300'><ItemsPresenter/></ScrollViewer></Border></Popup>
</Grid></ControlTemplate>");
    cb.ItemContainerStyle=(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBoxItem'><Setter Property='Foreground' Value='#"+Shade("202732")+@"'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'><Border CornerRadius='4' Padding='9,7' Background='{TemplateBinding Background}'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsSelected' Value='True'><Setter Property='Background' Value='#"+Shade("CFDEF7")+@"'/></Trigger><Trigger Property='IsHighlighted' Value='True'><Setter Property='Background' Value='#"+Shade("FFFFFF")+@"'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
}
void TestStyles(){
    Page(8);UpdateLayout();
    if(!(gear.Content is TextBlock)||((TextBlock)gear.Content).Text!="\uE713")throw new Exception("Gear");
    for(int m=0;m<2;m++){
        for(int i=0;i<styles.Length;i++){
            Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));stylePicker.SelectedIndex=i;UpdateLayout();
            if(current!=8||styleIndex!=i||stylePicker.SelectedIndex!=i)throw new Exception("Picker");
            SavePrefs();styleIndex=-1;LoadPrefs();
            if(styleIndex!=i||dark!=(m==1))throw new Exception("Saved style");
            if(m==0&&i==3)Capture("LightStyle.png");
            if(m==1&&i==1){scroll.ScrollToEnd();UpdateLayout();Capture("DarkStyle.png");scroll.ScrollToTop();}
        }
        Switch(false);UpdateLayout();
    }
    Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{}));stylePicker.SelectedIndex=0;UpdateLayout();Page(0);
}


static string Translate(string x){if(!en)return x;switch(x){case "Dateiendungen anzeigen":return "Show file extensions";
case "Versteckte Dateien anzeigen":return "Show hidden files";
case "Explorer mit „Dieser PC“ öffnen":return "Open Explorer at This PC";
case "Vollständigen Pfad im Fenstertitel zeigen":return "Show full path in title bar";
case "Transparenzeffekte reduzieren":return "Reduce transparency";
case "Dunkler App-Modus":return "Dark app mode";
case "Dunkle Taskleiste":return "Dark taskbar";
case "Taskansicht in der Taskleiste ausblenden":return "Hide Task View button";
case "Spielemodus aktivieren":return "Enable Game Mode";
case "Spielaufzeichnung deaktivieren":return "Disable game recording";
case "Werbe-ID deaktivieren":return "Disable advertising ID";
case "App-Starts für Startmenü nicht verfolgen":return "Stop tracking app launches for Start";
case "Zuletzt verwendete Dateien ausblenden":return "Hide recent files";
case "Windows-Tipps reduzieren":return "Reduce Windows tips";
case "Vorgeschlagene Apps reduzieren":return "Reduce app suggestions";
case "Zwischenablageverlauf deaktivieren":return "Disable clipboard history";
case "Automatischen Upload der Zwischenablage ausschalten":return "Disable automatic clipboard upload";
case "Mausspur ausschalten":return "Disable mouse trails";
case "Mausbeschleunigung ausschalten":return "Disable mouse acceleration";
case "Menüverzögerung auf 150 ms setzen":return "Set menu delay to 150 ms";
case "Fensteranimation beim Minimieren ausschalten":return "Disable minimize animations";
case "Explorer in getrenntem Prozess starten":return "Launch Explorer in a separate process";
case "Laufwerkbuchstaben einblenden":return "Show drive letters";
case "Kontrollkästchen zur Dateiauswahl":return "Use check boxes to select files";
case "Nur Symbole statt Miniaturansichten":return "Show icons instead of thumbnails";
case "Statusleiste im Explorer anzeigen":return "Show Explorer status bar";
case "Taskleiste links ausrichten (Windows 11)":return "Align taskbar left (Windows 11)";
case "Uhr mit Sekunden anzeigen (je nach Build)":return "Show seconds in clock (build dependent)";
case "Suchfeld der Taskleiste ausblenden":return "Hide taskbar search box";
case "App-Empfehlungen im Startmenü reduzieren":return "Reduce Start menu suggestions";
case "Tipps in Einstellungen reduzieren":return "Reduce Settings tips";
case "Sperrbildschirm-Tipps reduzieren":return "Reduce lock screen tips";
case "Einrastfunktion für Fenster ausschalten":return "Disable window snapping";
case "App-Zähler in der Taskleiste ausblenden":return "Hide taskbar badges";
case "Zuletzt verwendete Dateien nur im Explorer ausblenden":return "Hide recent files in Explorer only";
case "Häufig verwendete Ordner ausblenden":return "Hide frequent folders";
case "Hinweise von Synchronisierungsdiensten ausblenden":return "Hide sync provider notifications";
case "Infofenster für Dateien und Ordner abschalten":return "Disable file and folder tooltips";
case "App-Symbole auf Vorschaubildern ausblenden":return "Hide app icons on thumbnails";
case "Dateivorschau im Vorschaubereich deaktivieren":return "Disable preview handlers in the preview pane";
case "Webbrowser":return "Browsers";
case "Kommunikation":return "Communication";
case "Musik und Video":return "Music and video";
case "Büro und PDF":return "Office and PDF";
case "Bildbearbeitung":return "Graphics";
case "Spiele":return "Games";
case "Dateien":return "Files";
case "Entwicklung":return "Development";
case "Systemwerkzeuge":return "System tools";
case "Cloud und Transfer":return "Cloud and transfer";
case "Passwörter und VPN":return "Passwords and VPN";
case "Sonstige Programme":return "Other apps";
case "Ausbalanciert":return "Balanced";
case "Energiesparen":return "Power saver";
case "Höchstleistung":return "High performance";
case "Nachrichten":return "News";
case "Wetter":return "Weather";
case "Feedback-Hub":return "Feedback Hub";
case "Erste Schritte":return "Get Started";
case "Karten":return "Maps";
case "Personen":return "People";
case "3D-Viewer":return "3D Viewer";default:return x;}}
static bool test;
static string root=@"Software\";
static string[] defs={
@"Dateiendungen anzeigen|Explorer\Advanced|HideFileExt|0",
@"Versteckte Dateien anzeigen|Explorer\Advanced|Hidden|1",
@"Explorer mit „Dieser PC“ öffnen|Explorer\Advanced|LaunchTo|1",
@"Vollständigen Pfad im Fenstertitel zeigen|Explorer\CabinetState|FullPath|1",
@"Transparenzeffekte reduzieren|Themes\Personalize|EnableTransparency|0",
@"Dunkler App-Modus|Themes\Personalize|AppsUseLightTheme|0",
@"Dunkle Taskleiste|Themes\Personalize|SystemUsesLightTheme|0",
@"Taskansicht in der Taskleiste ausblenden|Explorer\Advanced|ShowTaskViewButton|0",
@"Spielemodus aktivieren|#GameBar|AutoGameModeEnabled|1",
@"Spielaufzeichnung deaktivieren|!GameDVR|AppCaptureEnabled|0",
@"Werbe-ID deaktivieren|!AdvertisingInfo|Enabled|0",
@"App-Starts für Startmenü nicht verfolgen|Explorer\Advanced|Start_TrackProgs|0",
@"Zuletzt verwendete Dateien ausblenden|Explorer\Advanced|Start_TrackDocs|0",
@"Windows-Tipps reduzieren|ContentDeliveryManager|SoftLandingEnabled|0",
@"Vorgeschlagene Apps reduzieren|ContentDeliveryManager|SystemPaneSuggestionsEnabled|0",
@"Zwischenablageverlauf deaktivieren|#Clipboard|EnableClipboardHistory|0",
@"Automatischen Upload der Zwischenablage ausschalten|#Clipboard|CloudClipboardAutomaticUpload|0",
@"Mausspur ausschalten|@Mouse|MouseTrails|0",
@"Mausbeschleunigung ausschalten|@Mouse|MouseSpeed|0",
@"Menüverzögerung auf 150 ms setzen|@Desktop|MenuShowDelay|150",
@"Fensteranimation beim Minimieren ausschalten|@Desktop\WindowMetrics|MinAnimate|0",
@"Explorer in getrenntem Prozess starten|Explorer\Advanced|SeparateProcess|1",
@"Laufwerkbuchstaben einblenden|Explorer|ShowDriveLettersFirst|0",
@"Kontrollkästchen zur Dateiauswahl|Explorer\Advanced|AutoCheckSelect|1",
@"Nur Symbole statt Miniaturansichten|Explorer\Advanced|IconsOnly|1",
@"Statusleiste im Explorer anzeigen|Explorer\Advanced|ShowStatusBar|1",
@"Taskleiste links ausrichten (Windows 11)|Explorer\Advanced|TaskbarAl|0",
@"Uhr mit Sekunden anzeigen (je nach Build)|Explorer\Advanced|ShowSecondsInSystemClock|1",
@"Suchfeld der Taskleiste ausblenden|Search|SearchboxTaskbarMode|0",
@"App-Empfehlungen im Startmenü reduzieren|ContentDeliveryManager|SubscribedContent-338388Enabled|0",
@"Tipps in Einstellungen reduzieren|ContentDeliveryManager|SubscribedContent-338393Enabled|0",
@"Sperrbildschirm-Tipps reduzieren|ContentDeliveryManager|RotatingLockScreenOverlayEnabled|0",
@"Einrastfunktion für Fenster ausschalten|@Desktop|WindowArrangementActive|0",
@"App-Zähler in der Taskleiste ausblenden|Explorer\Advanced|TaskbarBadges|0",
@"Zuletzt verwendete Dateien nur im Explorer ausblenden|Explorer|ShowRecent|0",
@"Häufig verwendete Ordner ausblenden|Explorer|ShowFrequent|0",
@"Hinweise von Synchronisierungsdiensten ausblenden|Explorer\Advanced|ShowSyncProviderNotifications|0",
@"Infofenster für Dateien und Ordner abschalten|Explorer\Advanced|ShowInfoTip|0",
@"App-Symbole auf Vorschaubildern ausblenden|Explorer\Advanced|ShowTypeOverlay|0",
@"Dateivorschau im Vorschaubereich deaktivieren|Explorer\Advanced|ShowPreviewHandlers|0"};
static string Explain(int i){
switch(i){
case 0:return L("Zeigt Endungen wie .pdf und .exe, damit du den Dateityp erkennst.","Shows extensions such as .pdf and .exe so you can identify file types.");
case 1:return L("Blendet versteckte Dateien und Ordner ein. Geschützte Systemdateien bleiben separat geregelt.","Shows hidden files and folders. Protected system files have a separate setting.");
case 2:return L("Öffnet neue Explorer-Fenster mit deinen Laufwerken statt mit der Startseite.","Opens Explorer at your drives instead of Home.");
case 3:return L("Zeigt in der Titelleiste den ganzen Ordnerpfad, soweit Windows ihn unterstützt.","Shows the full folder path in the title bar where supported.");
case 4:return L("Macht durchscheinende Windows-Flächen wie das Startmenü undurchsichtig.","Makes translucent surfaces such as the Start menu opaque.");
case 5:return L("Verwendet dunkle Farben in Apps, die dem Windows-Design folgen.","Uses dark colors in apps that follow the Windows theme.");
case 6:return L("Schaltet Taskleiste und Startmenü auf das dunkle Windows-Design um.","Uses the dark Windows theme for the taskbar and Start menu.");
case 7:return L("Entfernt die Schaltfläche für virtuelle Desktops. Win + Tab bleibt verfügbar.","Hides the virtual desktops button. Win + Tab still works.");
case 8:return L("Windows priorisiert beim Spielen die Ressourcen für das laufende Spiel.","Lets Windows prioritize resources for the game you are playing.");
case 9:return L("Deaktiviert die Windows-Aufnahme von Spielclips für dein Konto.","Turns off Windows game clip recording for your account.");
case 10:return L("Apps können die Windows-Werbe-ID nicht mehr für personalisierte Anzeigen nutzen.","Stops apps using the Windows advertising ID to personalize ads.");
case 11:return L("Windows erfasst App-Starts nicht mehr für die Liste häufig genutzter Apps.","Stops Windows tracking app launches for the most-used apps list.");
case 12:return L("Blendet zuletzt geöffnete Elemente in Start, Explorer und Sprunglisten aus.","Hides recent items in Start, Explorer and jump lists.");
case 13:return L("Reduziert eingeblendete Hinweise zu Windows-Funktionen.","Reduces pop-up tips about Windows features.");
case 14:return L("Reduziert Vorschläge für weitere Apps im Startmenü.","Reduces suggestions for additional apps in Start.");
case 15:return L("Win + V sammelt keine weiteren Einträge. Normales Kopieren und Einfügen bleibt möglich.","Stops Win + V collecting entries. Regular copy and paste still works.");
case 16:return L("Kopierte Inhalte werden nicht mehr automatisch mit anderen Geräten synchronisiert.","Stops automatic syncing of copied content to other devices.");
case 17:return L("Entfernt die nachlaufenden Zeigerbilder bei Mausbewegungen.","Removes the trail of pointer images when moving the mouse.");
case 18:return L("Der Mauszeiger reagiert gleichmäßiger auf schnelle und langsame Bewegungen.","Makes pointer movement more consistent at different mouse speeds.");
case 19:return L("Klassische Untermenüs öffnen sich nach 150 Millisekunden, wenn du darauf zeigst.","Classic submenus open after hovering for 150 milliseconds.");
case 20:return L("Fenster werden ohne Übergangsanimation minimiert und wiederhergestellt.","Minimizes and restores windows without a transition animation.");
case 21:return L("Trennt Ordnerfenster vom Desktop-Prozess. Das kann mehr Arbeitsspeicher benötigen.","Runs folder windows separately from the desktop shell. This may use more memory.");
case 22:return L("Zeigt neben dem Laufwerknamen auch den Buchstaben, etwa C:.","Shows the drive letter, such as C:, alongside the drive name.");
case 23:return L("Erleichtert die Auswahl mehrerer Dateien ohne gedrückte Strg-Taste.","Lets you select multiple files without holding Ctrl.");
case 24:return L("Ersetzt die Vorschaubilder von Fotos und Videos durch Dateisymbole.","Replaces photo and video thumbnails with file icons.");
case 25:return L("Zeigt unten im Explorer die Anzahl der Elemente und die aktuelle Auswahl.","Shows item and selection counts at the bottom of Explorer.");
case 26:return L("Verschiebt Start und angeheftete Apps unter Windows 11 an den linken Rand.","Moves Start and pinned apps to the left on Windows 11.");
case 27:return L("Ergänzt die Taskleistenuhr um Sekunden, sofern deine Windows-Version das unterstützt.","Adds seconds to the taskbar clock on supported versions of Windows.");
case 28:return L("Entfernt das Suchfeld. Mit Win + S kannst du weiterhin suchen.","Hides the search box. You can still search with Win + S.");
case 29:return L("Reduziert Hinweise auf empfohlene Apps in unterstützten Startmenü-Versionen.","Reduces promoted app recommendations on supported Start menu versions.");
case 30:return L("Reduziert vorgeschlagene Inhalte in den Windows-Einstellungen.","Reduces suggested content in Windows Settings.");
case 31:return L("Reduziert Hinweise und Fakten auf dem Sperrbildschirm, je nach Hintergrund.","Reduces tips and facts on the lock screen depending on the background.");
case 32:return L("Fenster docken beim Ziehen an den Bildschirmrand nicht mehr automatisch an.","Stops windows snapping automatically when dragged to the screen edge.");
case 33:return L("Entfernt Zähler auf App-Symbolen. Benachrichtigungen kommen weiterhin an.","Hides counts on app icons. Notifications still arrive.");
case 34:return L("Blendet die Liste auf der Explorer-Startseite aus, ohne Dateien zu löschen.","Hides the recent list on Explorer Home without deleting files.");
case 35:return L("Entfernt automatisch vorgeschlagene Ordner. Angeheftete Ordner bleiben sichtbar.","Hides automatically suggested folders. Pinned folders remain visible.");
case 36:return L("Unterdrückt Hinweise von Synchronisierungsdiensten im Explorer. Die Synchronisierung läuft weiter.","Hides sync provider notices in Explorer. File syncing continues.");
case 37:return L("Verhindert, dass Dateidetails beim Zeigen auf ein Element eingeblendet werden.","Stops file details popping up when you hover over an item.");
case 38:return L("Entfernt das kleine App-Symbol auf Miniaturansichten. Vorschaubilder bleiben erhalten.","Removes the small app icon on thumbnails without disabling thumbnails.");
case 39:return L("Der Explorer zeigt im Vorschaufenster keine Inhalte wie PDF-Seiten mehr an.","Stops preview handlers displaying file contents in the Explorer preview pane.");
default:throw new ArgumentOutOfRangeException("i");}}
static string[] D(int i){var d=defs[i].Split('|');d[0]=Translate(d[0]);return d;}
static string Key(int i){string k=D(i)[1];return (k.StartsWith("@")?"":root)+(k.StartsWith("@")?@"Control Panel\"+k.Substring(1):@"Microsoft\"+(k.StartsWith("#")?k.Substring(1):@"Windows\"+(k.StartsWith("!")?k.Substring(1):@"CurrentVersion\"+k)));}
static Dictionary<int,string> mock=new Dictionary<int,string>(); static string Read(int i){if(test)return mock.ContainsKey(i)?mock[i]:"-";
using(var k=Registry.CurrentUser.OpenSubKey(Key(i))){
string n=D(i)[2];object v=k==null?null:k.GetValue(n,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
if(v==null)return "-";
if(k.GetValueKind(n)!=(Str(i)?RegistryValueKind.String:RegistryValueKind.DWord)||!System.Text.RegularExpressions.Regex.IsMatch(v.ToString(),@"^-?\d+$"))throw new Exception(L("Unbekannter Wert bei ","Unexpected value for ")+D(i)[0]);
return v.ToString();}}
static bool Str(int i){return D(i)[1].StartsWith("@");}
static void Put(int i,string v){if(test){mock[i]=v;return;}
using(var k=Registry.CurrentUser.CreateSubKey(Key(i))){

if(v=="-")k.DeleteValue(D(i)[2],false);else k.SetValue(D(i)[2],Str(i)?(object)v:int.Parse(v),Str(i)?RegistryValueKind.String:RegistryValueKind.DWord);}

if(Read(i)!=v)throw new Exception(L("Prüfung fehlgeschlagen: ","Verification failed: ")+D(i)[0]);}
static string[] History(){return Directory.GetFiles(home,"*.undo").OrderByDescending(x=>x).ToArray();}
static bool Apply(int[] ids){if(!Protect(true))return false;
var lines=ids.Select(i=>i+"|"+Read(i)+"|"+D(i)[3]).ToArray();
string p=Path.Combine(home,DateTime.UtcNow.Ticks+".undo");
File.WriteAllLines(p+".tmp",lines);File.Move(p+".tmp",p);
foreach(int i in ids)Put(i,D(i)[3]);return true;}
static void Undo(){
var p=History().First();var rows=File.ReadAllLines(p).Select(x=>x.Split('|')).ToArray();
foreach(var a in rows){int i=int.Parse(a[0]);string v=Read(i);if(v!=a[1]&&v!=a[2])throw new Exception(L("Extern geändert: ","Changed externally: ")+D(i)[0]+L(". Keine Wiederherstellung.",". Restore cancelled."));}
if(!Protect(true))return;foreach(var a in rows){int k=int.Parse(a[0]);string now=Read(k);if(now!=a[1]&&now!=a[2])throw new Exception(L("Extern geändert","Changed externally"));}foreach(var a in rows)Put(int.Parse(a[0]),a[1]);File.Move(p,p+".done");}
static bool Ask(string s){return test||MessageBox.Show(s,Branding.Name,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
static void Info(string s){if(!test)MessageBox.Show(s,Branding.Name);}
static void Run(string file,string args="",bool admin=false){if((admin||file==PS&&!args.Contains("Get-NetIPConfiguration")&&!args.Contains("/batteryreport"))&&!Protect())return;if(test)return;Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true,WorkingDirectory=Environment.SystemDirectory,Verb=admin?"runas":""});}
static void Install(){
Directory.CreateDirectory(home);
File.Copy(typeof(Ashbyte).Assembly.Location,exe+".new",true);if(File.Exists(exe))File.Replace(exe+".new",exe,null);else File.Move(exe+".new",exe);
dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
dynamic shortcut=shell.CreateShortcut(link);shortcut.TargetPath=exe;shortcut.IconLocation=exe+",0";shortcut.WorkingDirectory=home;shortcut.Save();}
[STAThread]static int Main(string[] args){
try{
test=args.Contains("--test");
if(test){
home=Path.GetFullPath("test-"+Guid.NewGuid());Directory.CreateDirectory(home);link=Path.Combine(home,"test.lnk");exe=Path.Combine(home,Branding.StorageId+".exe");
if(Key(17)!=@"Control Panel\Mouse"||Key(8)!=@"Software\Microsoft\GameBar")throw new Exception("Path");
try{
Install();Install();if(!File.Exists(link)||!File.Exists(exe))throw new Exception("Setup");
dark=true;if(Protect()||!(accepted=Consent()))throw new Exception("Consent");simulateFailure=true;Apply(new[]{0});if(mock.Count!=0||History().Length!=0)throw new Exception("Gate");simulateFailure=false;var ids=Enumerable.Range(0,defs.Length).ToArray();Put(0,"1");Apply(ids);Put(0,"2");
try{Undo();throw new Exception("Conflict check");}catch(Exception e){if(!e.Message.StartsWith("Extern"))throw;}
Put(0,"0");Undo();if(Read(0)!="1"||ids.Skip(1).Any(i=>Read(i)!="-"))throw new Exception("Undo");
if(ids.Select(i=>Key(i)+"/"+D(i)[2]).Distinct().Count()!=ids.Length)throw new Exception("Duplicate");File.WriteAllText(pref,"de light");LoadPrefs();var w=new Ashbyte();w.ShowInTaskbar=false;w.Opacity=0;w.Show();if(w.Icon==null||Branding.AppIcon.PixelWidth!=256)throw new Exception("Icon");w.CheckDisks();w.TestUpdates();CheckFrame(w,true);w.Switch(false);w.UpdateLayout();CheckFrame(w,false);w.Capture("Brand-Light.png");w.TestStyles();w.Page(1);
if(w.applyButton.IsEnabled)throw new Exception("Empty selection");
w.Select(1,2,3);
string file=Path.Combine(home,"gaming.ashbyte"),legacy=Path.Combine(home,"profil.txt");
w.Select(0,32,33,39);w.SaveTo(file);w.Select(4);w.LoadFrom(file);if(!w.Selected().SequenceEqual(new[]{0,32,33,39}))throw new Exception("New profile");
w.Select(1,2,3);w.SaveTo(file);w.Select(4);w.LoadFrom(file);
if(!w.Selected().SequenceEqual(new[]{1,2,3})||History().Length!=0)throw new Exception("Roundtrip");
File.WriteAllLines(legacy,new[]{"4","8","9","20"});w.LoadFrom(legacy);
foreach(var invalid in new[]{"AshbyteProfile/1\n"+defs.Length,"AshbyteProfile/1\n1\n1","AshbyteProfile/1\n-1","AshbyteProfile/2\n1","AshbyteProfile/1\ncmd.exe","AshbyteProfile/1",new string('x',5000)}){
File.WriteAllText(file,invalid);try{w.LoadFrom(file);throw new Exception("Rejected profile");}catch(InvalidDataException){}
if(!w.Selected().SequenceEqual(new[]{4,8,9,20}))throw new Exception("Selection changed");}
w.Page(0);w.Page(1);w.UpdateLayout();w.Capture("Profile.png");
w.Switch(false);w.UpdateLayout();CheckFrame(w,true);w.Capture("ProfileDark.png");w.CheckSearch();w.TestRelease();w.scroll.ScrollToEnd();w.UpdateLayout();w.Capture("More.png");w.Switch(true);
for(int j=0;j<defs.Length;j++){if(String.IsNullOrWhiteSpace(Explain(j))||!(w.checks[j].Content is StackPanel))throw new Exception("Descriptions");}
if(w.Selected().Length!=4||!w.applyButton.IsEnabled)throw new Exception("Switch");
w.Switch(true);w.Switch(false);simulateFailure=true;w.Preview();if(w.current!=1||History().Length!=0)throw new Exception("Protection");simulateFailure=false;
w.Select(1,2,3);w.Preview();Undo();for(int i=0;i<pages.Length;i++){w.Page(i);w.Measure(new Size(1080,740));w.Arrange(new Rect(0,0,1080,740));w.UpdateLayout();if(i==4){if(w.boxes.Select(b=>b.Tag).Distinct().Count()!=108)throw new Exception("Katalog");w.boxes[0].IsChecked=true;w.boxes[1].IsChecked=true;w.boxes[107].IsChecked=true;w.Page(4);if(w.boxes.Count(b=>b.IsChecked==true)!=3)throw new Exception("Auswahl");w.UpdateLayout();w.Capture("katalog.png");if(icons.Count!=108)throw new Exception("Icons");simulateFailure=true;w.Batch(false).GetAwaiter().GetResult();if(w.chosen.Count!=1||!w.report.Contains("0x00000001")||!w.report.Contains("Erfolgreich"))throw new Exception("Batch");w.Batch(true).GetAwaiter().GetResult();if(w.busy||w.chosen.Count!=1||!w.report.Contains("0x00000001"))throw new Exception("Upgrade");simulateFailure=false;}if(w.body.ActualWidth<400)throw new Exception("Layout");}
w.report="";w.chosen.Clear();w.Page(4);w.Switch(false);w.UpdateLayout();w.Capture("Ashbyte-DE.png");w.scroll.ScrollToEnd();w.UpdateLayout();w.Capture("Bottom.png");var searchTest=w.body.Children.OfType<DockPanel>().SelectMany(x=>x.Children.OfType<TextBox>()).First();searchTest.Text="firefox";if(w.boxes.Count(x=>x.Visibility==Visibility.Visible)!=1)throw new Exception("Search");searchTest.Text="";var cat=w.body.Children.OfType<DockPanel>().SelectMany(x=>x.Children.OfType<ComboBox>()).First();for(int k=1;k<=12;k++){cat.SelectedIndex=k;if(w.boxes.Count(x=>x.Visibility==Visibility.Visible)!=9)throw new Exception("Category");}cat.SelectedIndex=0;searchTest.Text="LocalSend";if(w.boxes.Count(x=>x.Visibility==Visibility.Visible)!=1)throw new Exception("LocalSend");searchTest.Text="";w.Switch(true);w.UpdateLayout();w.Capture("Ashbyte-EN.png");w.Page(0);w.UpdateLayout();w.Capture("Overview.png");if(!dark||pages[0]!="Overview"||D(0)[0]!="Show file extensions")throw new Exception("Lang");for(int k=0;k<3;k++){for(int j=0;j<8;j++){w.Page(j);w.UpdateLayout();}if(k==0){w.Switch(false);w.Page(4);w.UpdateLayout();w.Capture("Light.png");}else w.Switch(true);}
File.WriteAllText("result.txt","OK: WinGet-only + self exclusion + settings + update detection + 108 icons, install/update without restore + Profiles + legacy + 7 rejection cases + Consent + Gate + EN/DE + theme.  "+defs.Length+" Werte, "+pages.Length+" Seiten, Setup und Update im Testordner, Vorschau, Konflikt, Undo, 108 IDs, Auswahl, simulierte Installation und Update");}
finally{File.Delete(link);File.Delete(exe);}
return 0;}
LoadPrefs();if(!typeof(Ashbyte).Assembly.Location.Equals(exe,StringComparison.OrdinalIgnoreCase)){
Install();Run(exe);return 0;}
var app=new Application();app.ShutdownMode=ShutdownMode.OnExplicitShutdown;if(!(accepted=Consent()))return 0;SavePrefs();var main=new Ashbyte();app.MainWindow=main;app.ShutdownMode=ShutdownMode.OnMainWindowClose;app.Run(main);return 0;
}catch(Exception e){if(test)File.WriteAllText("result.txt",e.ToString());else Info(e.Message);return 1;}}
static Brush C(string c){return (Brush)new BrushConverter().ConvertFromString("#"+Shade(c));}
static TextBlock T(string s,double size=14,string color="202732"){return new TextBlock{Text=s,FontSize=size,Foreground=C(color),TextWrapping=TextWrapping.Wrap,FontWeight=size>=17?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,3,0,4)};}
static B Btn(string s,Action action,bool primary=false){
var b=new B{Content=s,Foreground=primary?Brushes.White:C("213953"),Background=C(primary?"2158AF":"E6ECF5"),Padding=new Thickness(12,9,12,9),Margin=new Thickness(3),Cursor=System.Windows.Input.Cursors.Hand};
b.Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='4'><ContentPresenter VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter Property='Opacity' Value='0.74'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
b.Click+=(o,e)=>{try{action();}catch(Exception x){if(test)throw;Info(x.Message);}};return b;}
StackPanel body=new StackPanel(),nav=new StackPanel();ScrollViewer scroll=new ScrollViewer();List<B> tabs=new List<B>();
static string[] pages{get{return new string[]{L("Übersicht","Overview"),L("Optimieren","Tweaks"),L("Dienste","Services"),L("Apps & Speicher","Apps & storage"),L("Software","Software"),L("Diagnose","Diagnostics"),L("Verlauf","History"),L("Energie & Prozesse","Power & processes"),L("Einstellungen","Settings"),L("WinGet-Updates","WinGet updates")};}}
Ashbyte(){Loaded+=(o,e)=>{if(autoCheck&&!test)Scan();CheckRelease();};Closed+=(o,e)=>closed=true;AttachFrame(this);Closing+=(o,e)=>{if(busy){e.Cancel=true;Info(L("Bitte Auftrag anhalten und laufendes Paket abwarten.","Stop the queue and wait for the current package to finish."));}};Build();}
void Build(){UpdateFrame(this);Icon=Branding.AppIcon;Title=Branding.Title;if(!IsLoaded){Width=1100;Height=820;}MinWidth=900;MinHeight=590;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=C("F6F7F9");FontFamily=new FontFamily("Segoe UI");FontSize=14;
var grid=new DockPanel{Background=Background};Content=grid;var side=new Border{Background=C("E9EDF2"),Padding=new Thickness(16,18,16,16),Width=208,Child=nav};var rail=new DockPanel();side.Child=rail;var credit=new StackPanel{Margin=new Thickness(10,12,0,0)};credit.Children.Add(T("© "+Branding.Author,12,"58657A"));credit.Children.Add(T(Branding.Version,11,"58657A"));DockPanel.SetDock(credit,Dock.Bottom);rail.Children.Add(credit);gear=Btn("",()=>Page(8));var symbol=T("\uE713",19);symbol.FontFamily=new FontFamily("Segoe MDL2 Assets");symbol.Margin=new Thickness(0);gear.Content=symbol;gear.ToolTip=pages[8];gear.HorizontalAlignment=HorizontalAlignment.Left;gear.Padding=new Thickness(10);System.Windows.Automation.AutomationProperties.SetName(gear,pages[8]);DockPanel.SetDock(gear,Dock.Bottom);rail.Children.Add(gear);rail.Children.Add(new ScrollViewer{Content=nav,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});grid.Children.Add(side);
var top=new DockPanel{Margin=new Thickness(25,12,24,0)};DockPanel.SetDock(top,Dock.Top);grid.Children.Add(top);
protection=T(State(),13,"586579");protection.VerticalAlignment=VerticalAlignment.Center;releaseHint=Btn("",()=>Run("https://github.com/Aschefn/Ashbyte/releases/latest"),true);DockPanel.SetDock(releaseHint,Dock.Right);top.Children.Add(releaseHint);ShowRelease();top.Children.Add(protection);
nav.Children.Add(Branding.Logo(dark));
for(int j=0;j<8;j++){int i=j;var b=Btn(pages[i],()=>Page(i));tabs.Add(b);nav.Children.Add(b);}
footer=new Border{Background=C("FFFFFF"),Padding=new Thickness(18,12,18,12),BorderThickness=new Thickness(0,1,0,0),BorderBrush=C("DFE3EA")};DockPanel.SetDock(footer,Dock.Bottom);grid.Children.Add(footer);scroll.Content=body;scroll.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;grid.Children.Add(scroll);body.Margin=new Thickness(25,20,25,24);Page(0);}
void Row(string title,string desc,params UIElement[] buttons){
var dock=new DockPanel();var actions=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};foreach(var b in buttons)actions.Children.Add(b);
DockPanel.SetDock(actions,Dock.Right);dock.Children.Add(actions);var labels=new StackPanel{Margin=new Thickness(0,0,12,0)};labels.Children.Add(T(title,17));if(desc!="")labels.Children.Add(T(desc,13,"586579"));dock.Children.Add(labels);
body.Children.Add(new Border{Background=C("FFFFFF"),CornerRadius=new CornerRadius(5),Padding=new Thickness(19,13,16,13),Margin=new Thickness(0,5,0,5),Child=dock});}
void Label(string s){body.Children.Add(T("\n"+s.ToString(),12,"2554A4"));}
Dictionary<int,CheckBox> checks=new Dictionary<int,CheckBox>();
int[] Selected(){return checks.Where(x=>x.Value.IsChecked==true).Select(x=>x.Key).ToArray();}
Border footer;
TextBlock summary;
B applyButton;
string profileName="";
bool selecting;
void RefreshChoice(){
foreach(var section in sections)RenderSection(section);int count=Selected().Length;
summary.Text=(profileName==""?"":profileName+"   ·   ")+count+L(" ausgewählt"," selected");
applyButton.IsEnabled=count>0;
applyButton.Opacity=count>0?1:.55;}
void Select(params int[] ids){Choose("",ids);}
void Choose(string name,params int[] ids){
selecting=true;
foreach(var x in checks)x.Value.IsChecked=x.Value.IsEnabled&&ids.Contains(x.Key);
selecting=false;profileName=name;RefreshChoice();}
void SaveTo(string path){
var ids=Selected().OrderBy(i=>i).ToArray();
if(ids.Length==0)throw new InvalidOperationException(L("Bitte zuerst Optionen auswählen.","Select options first."));
if(!path.EndsWith(".ashbyte",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(L("Dateiendung .ashbyte verwenden.","Use the .ashbyte extension."));
File.WriteAllLines(path,new[]{"AshbyteProfile/1"}.Concat(ids.Select(i=>i.ToString())));
profileName=Path.GetFileName(path);RefreshChoice();}
void LoadFrom(string path){
var bad=new InvalidDataException(L("Ungültiges oder nicht unterstütztes Profil. Die Auswahl bleibt unverändert.","Invalid or unsupported profile. Selection unchanged."));
bool legacy=path.EndsWith(".txt",StringComparison.OrdinalIgnoreCase);
if(!legacy&&!path.EndsWith(".ashbyte",StringComparison.OrdinalIgnoreCase))throw bad;
string[] lines;
using(var file=File.OpenRead(path)){
if(file.Length>4096)throw bad;
using(var reader=new StreamReader(file))lines=reader.ReadToEnd().TrimEnd('\r','\n').Replace("\r","").Split('\n');}
if(!legacy&&lines[0]!="AshbyteProfile/1")throw bad;
var ids=new List<int>();
foreach(var line in lines.Skip(legacy?0:1)){
int i;if(!int.TryParse(line,out i)||i<0||i>=defs.Length||line!=i.ToString()||ids.Contains(i))throw bad;
if(!checks[i].IsEnabled)throw new InvalidOperationException(L("Gesperrte Option: ","Locked option: ")+D(i)[0]);
ids.Add(i);}
if(ids.Count==0)throw bad;
Choose(Path.GetFileName(path),ids.ToArray());}
void SaveProfile(){
if(Selected().Length==0){Info(L("Bitte zuerst Optionen auswählen.","Select options first."));return;}
var dlg=new SaveFileDialog{Title=L("Profil speichern","Save profile"),Filter=Branding.Name+" (*.ashbyte)|*.ashbyte",DefaultExt=".ashbyte",AddExtension=true,OverwritePrompt=true,FileName=Branding.Name+"-Profil.ashbyte"};
if(dlg.ShowDialog(this)==true)SaveTo(dlg.FileName);}
void OpenProfile(){
var dlg=new OpenFileDialog{Title=L("Profil laden","Load profile"),Filter=Branding.Name+" (*.ashbyte)|*.ashbyte|"+L("Ältere Profile","Legacy profiles")+" (*.txt)|*.txt",CheckFileExists=true};
if(dlg.ShowDialog(this)==true)LoadFrom(dlg.FileName);}
class Section {
    internal string Title;
    internal B Toggle;
    internal StackPanel Items=new StackPanel();
    internal List<int> Ids=new List<int>();
    internal bool Open;
}
readonly List<Section> sections=new List<Section>();
TextBox findTweak;
TextBlock matches;
void AddSearch(){
    sections.Clear();
    var line=new DockPanel{Margin=new Thickness(0,0,0,10)};
    var caption=T(L("Suche","Search"));caption.VerticalAlignment=VerticalAlignment.Center;
    caption.Margin=new Thickness(0,0,14,0);line.Children.Add(caption);
    var clear=Btn("×",()=>{findTweak.Clear();findTweak.Focus();});
    clear.ToolTip=L("Suche löschen","Clear search");DockPanel.SetDock(clear,Dock.Right);line.Children.Add(clear);
    matches=T("",13,"586579");matches.VerticalAlignment=VerticalAlignment.Center;
    matches.Margin=new Thickness(12,0,9,0);DockPanel.SetDock(matches,Dock.Right);line.Children.Add(matches);
    findTweak=new TextBox{FontSize=14,Padding=new Thickness(9,6,9,6),Background=C("FFFFFF"),Foreground=C("202732"),BorderBrush=C("CAD6E9"),VerticalAlignment=VerticalAlignment.Center};
    System.Windows.Automation.AutomationProperties.SetName(findTweak,L("Optimierungen suchen","Search tweaks"));
    findTweak.TextChanged+=(o,e)=>FilterTweaks();
    findTweak.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)findTweak.Clear();};
    line.Children.Add(findTweak);body.Children.Add(line);
}
void SectionStart(string title){
    var s=new Section{Title=title};
    s.Toggle=Btn("",()=>{s.Open=!s.Open;RenderSection(s);});
    s.Toggle.Margin=new Thickness(0,3,0,3);
    s.Toggle.Padding=new Thickness(13,10,13,10);
    sections.Add(s);body.Children.Add(s.Toggle);body.Children.Add(s.Items);
}
void RenderSection(Section s){
    int shown=s.Ids.Count(i=>checks[i].Visibility==Visibility.Visible);
    int selected=s.Ids.Count(i=>checks[i].IsChecked==true);
    s.Toggle.Visibility=shown>0?Visibility.Visible:Visibility.Collapsed;
    s.Items.Visibility=s.Open&&shown>0?Visibility.Visible:Visibility.Collapsed;
    var row=new DockPanel();
    var count=T((selected>0?selected+L(" gewählt"," selected")+"   ·   ":"")+shown,13,selected>0?"2554A4":"586579");
    count.Margin=new Thickness(0);DockPanel.SetDock(count,Dock.Right);row.Children.Add(count);
    var head=T((s.Open?"⌄    ":"›    ")+s.Title,14);head.Margin=new Thickness(0);head.FontWeight=FontWeights.SemiBold;
    row.Children.Add(head);s.Toggle.Content=row;
    System.Windows.Automation.AutomationProperties.SetName(s.Toggle,s.Title+(s.Open?L(", geöffnet",", expanded"):L(", geschlossen",", collapsed")));
}
HashSet<string> beforeFilter;
void FilterTweaks(){
    var words=findTweak.Text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
    if(words.Length>0&&beforeFilter==null)beforeFilter=new HashSet<string>(sections.Where(s=>s.Open).Select(s=>s.Title));
    int total=0;
    foreach(var s in sections){
        foreach(int i in s.Ids){
            string hay=s.Title+" "+D(i)[0]+" "+Explain(i)+" "+D(i)[2];
            bool hit=words.All(w=>hay.IndexOf(w,StringComparison.CurrentCultureIgnoreCase)>=0);
            checks[i].Visibility=hit?Visibility.Visible:Visibility.Collapsed;
            if(hit)total++;
        }
        if(words.Length>0)s.Open=true;
        else if(beforeFilter!=null)s.Open=beforeFilter.Contains(s.Title);
        RenderSection(s);
    }
    if(words.Length==0)beforeFilter=null;
    matches.Text=total==0?L("Keine Treffer","No matches"):total+" / "+defs.Length;
}
void CheckSearch(){
    if(sections.Count!=6||sections.Sum(s=>s.Ids.Count)!=40)throw new Exception("Groups");
    var old=Selected();
    sections[1].Toggle.RaiseEvent(new RoutedEventArgs(B.ClickEvent));
    findTweak.Text="werbe-ID";
    if(checks[10].Visibility!=Visibility.Visible||checks.Values.Count(b=>b.Visibility==Visibility.Visible)!=1)throw new Exception("filter");
    findTweak.Text="keinTreffer123";
    if(sections.Any(s=>s.Toggle.Visibility==Visibility.Visible))throw new Exception("empty");
    findTweak.Clear();
    if(!sections[1].Open||!Selected().SequenceEqual(old))throw new Exception("restore search");
    sections[1].Toggle.RaiseEvent(new RoutedEventArgs(B.ClickEvent));
    findTweak.Text="Explorer";UpdateLayout();Capture("Search.png");findTweak.Clear();
    sections.Last().Toggle.RaiseEvent(new RoutedEventArgs(B.ClickEvent));
}
static bool githubCheck=true;
string newer="";
B releaseHint;
static string NewRelease(string json){
    var obj=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
    object tag;
    if(obj==null||!obj.TryGetValue("tag_name",out tag)||!(tag is string))return "";
    string value=(string)tag;
    if(value.StartsWith("v"))value=value.Substring(1);
    Version next;
    if(!System.Text.RegularExpressions.Regex.IsMatch(value,@"^\d+\.\d+\.\d+$")||!Version.TryParse(value,out next))return "";
    return next>new Version(Branding.Release)?next.ToString():"";
}
static string FetchRelease(){
    System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
    var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://api.github.com/repos/Aschefn/Ashbyte/releases/latest");
    req.UserAgent="Ashbyte/"+Branding.Release;
    req.Timeout=10000;req.ReadWriteTimeout=10000;
    using(var response=req.GetResponse())
    using(var reader=new StreamReader(response.GetResponseStream()))return NewRelease(reader.ReadToEnd());
}
void ShowRelease(){
    releaseHint.Visibility=githubCheck&&newer!=""?Visibility.Visible:Visibility.Collapsed;
    releaseHint.Content="Ashbyte "+newer+L(" verfügbar ↗"," available ↗");
}
bool fetching;
async void CheckRelease(){
    if(fetching||!githubCheck||test||closed)return;
    fetching=true;
    try{newer=await System.Threading.Tasks.Task.Run(()=>FetchRelease());}
    catch(System.Net.WebException){}
    catch(Exception ex){Debug.WriteLine(ex.Message);}
    finally{fetching=false;if(!closed)ShowRelease();}
}
void TestRelease(){
    foreach(string tag in new[]{"v1.0.3","v"+Branding.Release,"v2.0.0-beta.1","invalid"})
        if(NewRelease("{\"tag_name\":\""+tag+"\"}")!="")throw new Exception("old release");
    newer=NewRelease("{\"tag_name\":\"v99.1.10\"}");ShowRelease();
    if(newer!="99.1.10"||releaseHint.Visibility!=Visibility.Visible)throw new Exception("release");
    githubCheck=false;ShowRelease();
    if(releaseHint.Visibility!=Visibility.Collapsed)throw new Exception("off");
    newer="";githubCheck=true;ShowRelease();
}

void Tune(){beforeFilter=null;AddSearch();
int[] prior=Selected();string previous=profileName;
var bar=new WrapPanel{Margin=new Thickness(0,0,0,12)};

var label=T(L("Vorlagen","Presets"),14,"586579");label.Margin=new Thickness(0,11,15,0);bar.Children.Add(label);
bar.Children.Add(Btn(L("Alltag","Everyday"),()=>Choose(L("Alltag","Everyday"),0,2,10,13,14)));
bar.Children.Add(Btn("Gaming",()=>Choose("Gaming",4,8,9,20)));
bar.Children.Add(Btn(L("Privatsphäre","Privacy"),()=>Choose(L("Privatsphäre","Privacy"),10,11,12,13,14,15,16)));
body.Children.Add(bar);
var controls=new DockPanel();
summary=T("",13,"586579");summary.VerticalAlignment=VerticalAlignment.Center;summary.TextWrapping=TextWrapping.NoWrap;summary.TextTrimming=TextTrimming.CharacterEllipsis;
applyButton=Btn(L("Anwenden","Apply"),Preview,true);applyButton.FontWeight=FontWeights.SemiBold;applyButton.Padding=new Thickness(24,11,24,11);
DockPanel.SetDock(applyButton,Dock.Right);controls.Children.Add(applyButton);
foreach(var b in new[]{Btn(L("Profil laden…","Load profile…"),OpenProfile),Btn(L("Profil speichern…","Save profile…"),SaveProfile)}){
DockPanel.SetDock(b,Dock.Left);controls.Children.Add(b);}
summary.Margin=new Thickness(12,0,12,0);controls.Children.Add(summary);footer.Child=controls;
checks.Clear();


for(int i=0;i<defs.Length;i++){
if(i==33)SectionStart(L("Taskleiste und Explorer aufräumen","Simplify the taskbar and Explorer"));if(i==21)SectionStart(L("Weitere Explorer- und Desktopoptionen","More Explorer and desktop settings"));if(i==0||i==8||i==10||i==17)SectionStart(i==0?L("Explorer & Design","Explorer & appearance"):i==8?L("Gaming","Gaming"):i==10?L("Datenschutz","Privacy"):L("Eingabe & Bewegung","Input & motion"));
var d=D(i);var box=new CheckBox{Foreground=C("222B39"),Content=d[0],Margin=new Thickness(10,9,0,9),ToolTip=@"HKCU\"+Key(i)+"\n"+d[2]+" → "+d[3]};
try{if(Read(i)==d[3]){box.Content+=L("    ✓ gesetzt","    ✓ applied");box.Foreground=C("2554A4");}}catch{box.IsEnabled=false;box.Content+=L("   gesperrt","   locked");}
var panel=new StackPanel();
var title=T(box.Content.ToString(),14);title.Foreground=box.Foreground;title.Margin=new Thickness(0);
panel.Children.Add(title);
var hint=T(Explain(i),12,"58657A");hint.Margin=new Thickness(0,3,0,0);panel.Children.Add(hint);
box.HorizontalContentAlignment=HorizontalAlignment.Stretch;box.Content=panel;
System.Windows.Automation.AutomationProperties.SetName(box,d[0]);
System.Windows.Automation.AutomationProperties.SetHelpText(box,Explain(i));
checks[i]=box;box.Checked+=boxChange;box.Unchecked+=boxChange;sections.Last().Ids.Add(i);sections.Last().Items.Children.Add(box);}
FilterTweaks();Choose(previous,prior);}void boxChange(object sender,RoutedEventArgs e){if(!selecting){profileName="";RefreshChoice();}}
void Preview(){
var ids=Selected().Where(i=>Read(i)!=D(i)[3]).ToArray();if(ids.Length==0){Info(L("Keine offenen Änderungen ausgewählt.","No pending changes selected."));return;}
if(Ask(string.Join("\n",ids.Select(i=>D(i)[0]+"   "+Read(i)+" → "+D(i)[3]))+L("\n\n– bedeutet nicht gesetzt. Werte sichern und übernehmen?\nManche Änderungen erfordern eine erneute Anmeldung.","\n\nA dash means unset. Back up and apply these values?\nSome changes require signing out."))){if(Apply(ids))Page(6);}}




static string Sys(string s){return Path.Combine(Environment.SystemDirectory,s);}
void Tool(string name,string hint,string target,string args="",bool admin=false){
Row(name,hint,Btn(admin?L("Als Admin","Run as admin"):L("Öffnen","Open"),()=>{if(!admin||Ask(name+L(" starten?\n"," – start?\n")+hint+"\n"+args))Run(target.Contains(":")?target:Sys(target),args,admin);}));}
void Service(string id,string hint){
try{using(var sc=new ServiceController(id)){
bool on=sc.Status==ServiceControllerStatus.Running;
var mode=new ComboBox{Width=112,VerticalAlignment=VerticalAlignment.Center,Padding=new Thickness(4),ItemsSource=new[]{L("Starttyp …","Startup type…"),L("Automatisch","Automatic"),L("Manuell","Manual"),L("Deaktiviert","Disabled")},SelectedIndex=0};
mode.SelectionChanged+=(sender,ev)=>{int choice=mode.SelectedIndex;if(choice<1)return;string label=mode.SelectedItem.ToString();mode.SelectedIndex=0;
try{if(Ask(id+L(" beim Systemstart: "," at startup: ")+label+"?\n"+hint+L("\nBisheriger Startwert: ","\nPrevious startup value: ")+Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\"+id,"Start","?")+L(" (2 automatisch, 3 manuell, 4 deaktiviert).\nKeine Profilsicherung. Windows kann die Änderung ablehnen."," (2 automatic, 3 manual, 4 disabled).\nNo profile backup. Windows may reject this change.")))Run(PS,"-NoProfile -NoExit -Command \"Set-Service -Name "+id+" -StartupType "+new[]{"","Automatic","Manual","Disabled"}[choice]+" -ErrorAction Stop; Get-Service "+id+" | Select-Object Name,StartType\"",true);}catch(Exception ex){Info(ex.Message);}};
string start=Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\"+id,"Start","?"));

Row(sc.DisplayName,hint+" · "+sc.Status+" · "+(start=="2"?L("Automatisch","Automatic"):start=="3"?L("Manuell","Manual"):start=="4"?L("Deaktiviert","Disabled"):L("Unbekannt","Unknown")),mode,Btn(on?L("Stoppen","Stop"):L("Starten","Start"),()=>{
if(Ask(hint+"\n"+id+L(" einmalig "," – ")+(on?L("stoppen","stop"):L("starten","start"))+L("? Der Starttyp bleibt erhalten.","? Startup type will stay the same."))){
if(!Protect())return;var p=Process.Start(new ProcessStartInfo(Sys("sc.exe"),(on?"stop ":"start ")+id){UseShellExecute=true,Verb="runas"});
p.EnableRaisingEvents=true;p.Exited+=(o,e)=>Dispatcher.BeginInvoke(new Action(()=>{if(p.ExitCode!=0)Info(L("Dienst meldet Fehler ","Service error ")+p.ExitCode);Page(2);}));}}));}}
catch{Row(id,L("Dienst nicht verfügbar","Service unavailable"));}}
static double UsedPart(long total,long free){
return total<=0?0:Math.Max(0,Math.Min(1,1.0-(double)free/total));}
static string Space(long bytes){
double gb=bytes/1073741824d;
return (gb>=1024?gb/1024:gb).ToString("0.#",System.Globalization.CultureInfo.GetCultureInfo(en?"en-US":"de-DE"))+(gb>=1024?" TB":" GB");}
List<Tuple<Grid,Border,double>> meters=new List<Tuple<Grid,Border,double>>();
void DiskPanel(){
meters.Clear();
var hero=new StackPanel();
hero.Children.Add(T(test?Branding.Title:Environment.MachineName,22));
foreach(var drive in DriveInfo.GetDrives()){
try{
if(drive.DriveType!=DriveType.Fixed||!drive.IsReady)continue;
long total=drive.TotalSize,free=drive.TotalFreeSpace;
if(total<=0)continue;
double used=UsedPart(total,free);
var line=new DockPanel{Margin=new Thickness(0,11,0,2)};
string id=drive.Name.TrimEnd('\\');
string caption=id;
try{if(!test&&!String.IsNullOrWhiteSpace(drive.VolumeLabel))caption+="   "+drive.VolumeLabel;}catch(IOException){}catch(UnauthorizedAccessException){}
var pct=T((100*used).ToString("0")+" % "+L("belegt","used"),14);pct.FontWeight=FontWeights.SemiBold;
DockPanel.SetDock(pct,Dock.Right);line.Children.Add(pct);
var size=T(Space(free)+L(" frei von "," free of ")+Space(total),14,"455A72");size.Margin=new Thickness(16,3,22,4);DockPanel.SetDock(size,Dock.Right);line.Children.Add(size);
var title=T(caption,15);title.TextWrapping=TextWrapping.NoWrap;title.TextTrimming=TextTrimming.CharacterEllipsis;title.FontWeight=FontWeights.SemiBold;
line.Children.Add(title);hero.Children.Add(line);
var track=new Grid{Height=8,Margin=new Thickness(0,2,0,4)};
track.Children.Add(new Border{Background=C("CAD6E9"),CornerRadius=new CornerRadius(4)});
var scale=new ScaleTransform(1,1);
var fill=new Border{Background=C("2554A4"),CornerRadius=new CornerRadius(4),RenderTransform=scale,HorizontalAlignment=HorizontalAlignment.Left};
track.Children.Add(fill);
track.SizeChanged+=(o,e)=>fill.Width=e.NewSize.Width*used;
track.Loaded+=(o,e)=>{
fill.Width=track.ActualWidth*used;
if(!SystemParameters.ClientAreaAnimation)return;
var animation=new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromMilliseconds(850)){EasingFunction=new System.Windows.Media.Animation.QuadraticEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut},FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop};
scale.BeginAnimation(ScaleTransform.ScaleXProperty,animation);};
hero.Children.Add(track);meters.Add(Tuple.Create(track,fill,used));
}catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}}
if(meters.Count==0)hero.Children.Add(T(L("Keine lokalen Laufwerke verfügbar.","No local drives available.")));
body.Children.Add(new Border{Child=hero,Padding=new Thickness(23,14,23,17),CornerRadius=new CornerRadius(7),Background=C("E2EBFA")});}
void TestUpdates(){
int skip;
string listing="Name                Id                  Version    Verfügbar Quelle\n-------------------------------------------------------------------\nMozilla Firefox     Mozilla.Firefox     120.0      121.0     winget\nVLC media player    VideoLAN.VLC        3.0.20     3.0.21    winget\n2 Aktualisierungen verfügbar.\n";
string own=String.Format("{0,-20}{1,-20}{2,-11}{3,-10}winget\n","Ashbyte","Aschefn.Ashbyte","1.0","2.0");
string same=String.Format("{0,-20}{1,-20}{2,-11}{3,-10}winget\n","Same","Vendor.Same","1.0","1.0");
string mix=listing.Replace("Mozilla Firefox",own+same+"Mozilla Firefox").Replace("VLC media player","VLC media player").Replace("\n","\r\n");
if(ParseUpdates(mix,0,out skip).Count!=2||ValidId("Aschefn.Ashbyte")||ValidId("Ashbyte")||ValidId("Bad;ID"))throw new Exception("Self filter");
if(ParseUpdates(listing.Replace("Mozilla Firefox","Ashbyte        "),0,out skip).Count!=1)throw new Exception("Self name");
if(ParseUpdates("Kein installiertes Paket gefunden, das den Eingabekriterien entspricht.",unchecked((int)0x8A150014),out skip).Count!=0)throw new Exception("No matches");
if(ParseUpdates(listing.Replace("Mozilla Firefox     Mozilla.Firefox     120.0      121.0     winget","Mozilla Firefox   Mozilla.Firefox 120.0 121.0 winget"),0,out skip).Count!=2)throw new Exception("Flexible spacing");
pending=ParseUpdates(listing,0,out skip);
if(pending.Count!=2||skip!=0||pending[1].New!="3.0.21"||pending[0].Id!="Mozilla.Firefox")throw new Exception("DE update list");
if(ParseUpdates(listing.Replace("Verfügbar","Available").Replace("Mozilla.Firefox","Mozilla.Firefo…"),0,out skip).Count!=1||skip!=1)throw new Exception("EN update list");
if(ParseUpdates("No available upgrade found.",0,out skip).Count!=0)throw new Exception("Empty");
bool failed=false;try{ParseUpdates("error",1,out skip);}catch{failed=true;}if(!failed)throw new Exception("Update error");
ReadPrefs("en\nmode=light\nupdates=off");SavePrefs();ReadPrefs("de");LoadPrefs();if(!en||autoCheck||dark)throw new Exception("Preferences");
ReadPrefs("de");if(en||!autoCheck||!dark)throw new Exception("Default");
checkedAt=DateTime.Now;
Page(0);UpdateLayout();Capture("UpdatesHome.png");Page(4);UpdateLayout();Capture("SoftwareWing.png");Page(9);UpdateLayout();Capture("UpdatesList.png");Page(8);UpdateLayout();Capture("Settings.png");
testLaunches.Clear();RunUpdates(pending.ToArray());if(busy||pending.Count!=1||pending[0].Id!="Mozilla.Firefox"||!testLaunches.SequenceEqual(new[]{"upgrade Mozilla.Firefox","upgrade VideoLAN.VLC"}))throw new Exception("Update queue");testLaunches.Clear();pending.Clear();updateReport="";checkedAt=default(DateTime);Page(0);}

void CheckDisks(){
if(!dark||UsedPart(100,40)!=0.6||UsedPart(100,100)!=0||UsedPart(100,0)!=1||UsedPart(0,0)!=0)throw new Exception("Disk calculations");
UpdateLayout();
var frame=new System.Windows.Threading.DispatcherFrame();
var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1200)};
var mid=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(320)};mid.Tick+=(o,e)=>{mid.Stop();if(meters.Count>0)File.WriteAllText("mid.txt",((ScaleTransform)meters[0].Item2.RenderTransform).ScaleX.ToString());};mid.Start();timer.Tick+=(o,e)=>{timer.Stop();frame.Continue=false;};timer.Start();System.Windows.Threading.Dispatcher.PushFrame(frame);
foreach(var meter in meters){
double width=meter.Item2.ActualWidth*((ScaleTransform)meter.Item2.RenderTransform).ScaleX;
if(meter.Item1.ActualWidth<=0||Math.Abs(width-meter.Item1.ActualWidth*meter.Item3)>1)throw new Exception("Disk bar");}
File.WriteAllText("drives.txt","Drives: "+meters.Count+" / Animation: "+SystemParameters.ClientAreaAnimation);
Capture("Ashbyte-Overview.png");}

void Page(int n){if(busy){Info(L("Bitte den laufenden Auftrag abwarten.","Please wait for the current operation."));return;}
footer.Visibility=(n==1||n==4)?Visibility.Visible:Visibility.Collapsed;current=n;gear.Background=C(n==8?"CFDEF7":"E9EDF2");protection.Text=(n==4||n==9)?L("Software · WinGet","Software · WinGet"):State();body.Children.Clear();scroll.ScrollToTop();for(int i=0;i<tabs.Count;i++){tabs[i].Background=C(i==(n==9?4:n)?"CFDEF7":"E9EDF2");tabs[i].Foreground=C(i==(n==9?4:n)?"154899":"39475B");}
body.Children.Add(T(pages[n==9?4:n],27));body.Children.Add(T(new[]{L("Dein PC auf einen Blick","Your PC at a glance"),L("Lade ein Profil oder wähle Optionen aus. Vor dem Anwenden siehst du alle Änderungen.","Load a profile or choose options. Review changes before applying them."),L("Der Starttyp gilt dauerhaft. Für den aktuellen Status erneut auf Dienste klicken.","Startup types persist. Click Services again to refresh."),L("Windows zeigt die Details vor dem Entfernen an.","Windows shows details before removal."),L("108 Programme in 12 Kategorien. Lizenzfragen im WinGet-Terminal bestätigen.","108 apps in 12 categories. Review license prompts in the WinGet terminal."),L("Externe Windows-Fenster verwalten ihre Änderungen selbst.","Changes made in external Windows tools are managed separately."),L("Gesicherte Registry-Werte dieses Benutzerkontos.","Registry backups for this user account."),L("Energiepläne und laufende Programme. Änderungen gelten außerhalb des Profilverlaufs.","Power plans and running applications. Changes are outside profile history."),L("Deine Auswahl wird auf diesem PC gespeichert.","Your preferences are saved on this PC."),L("Neue Versionen installierter Programme aus der WinGet-Quelle. Ashbyte selbst ist ausgeschlossen.","New versions of installed apps from the WinGet source. Ashbyte itself is excluded.")}[n]+"\n",14,"57677D"));
switch(n){
case 8:Settings();break;case 9:SoftwareTabs(true);Updates();break;case 0:
DiskPanel();
Label(L("Schnellzugriff","Quick access"));
Row(L("Dein Profil","Your profile"),L("40 Optionen für Windows, Gaming und Datenschutz","40 Windows, gaming and privacy options"),Btn(L("Anpassen","Customize"),()=>Page(1),true));
Row(L("Speicher aufräumen","Free up storage"),L("Apps entfernen und temporäre Dateien prüfen","Remove apps and review temporary files"),Btn(L("Ansehen","Review"),()=>Page(3)));
Tool(L("Energie & Akku","Power & battery"),L("Leistungsmodus oder Energiesparen auswählen","Select performance or energy saving mode"),"ms-settings:powersleep");
Tool(L("Autostart","Startup apps"),L("Programme beim Anmelden verwalten","Manage apps launched at sign-in"),"ms-settings:startupapps");break;
case 1:Tune();break;
case 2:
Service("WSearch",L("Stopp unterbricht die Suchindizierung","Stopping pauses search indexing"));Service("Spooler",L("Stopp unterbricht Druckaufträge","Stopping interrupts print jobs"));Service("SysMain",L("Stopp unterbricht das Vorladen von Apps","Stopping pauses app preloading"));Service("XblAuthManager",L("Stopp kann Xbox-Anmeldungen verhindern","Stopping may prevent Xbox sign-in"));Service("MapsBroker",L("Stopp pausiert Offlinekarten-Updates","Stopping pauses offline map updates"));Tool(L("Alle Dienste","All services"),L("Starttyp und Abhängigkeiten verwalten","Manage startup types and dependencies"),"services.msc");break;
case 3:
Tool(L("Installierte Apps","Installed apps"),L("Vorinstallierte und eigene Apps deinstallieren","Uninstall built-in and user apps"),"ms-settings:appsfeatures");
Tool(L("Speicheroptimierung","Storage Sense"),L("Temporäre Dateien und automatische Bereinigung","Temporary files and automatic cleanup"),"ms-settings:storagesense");
Tool(L("Datenträgerbereinigung","Disk Cleanup"),L("Dateikategorien selbst auswählen","Select file categories"),"cleanmgr.exe");
Tool(L("Laufwerke optimieren","Optimize drives"),L("Medientyp und Optimierungsstatus prüfen","Check media type and optimization status"),"dfrgui.exe");
Tool("Downloads",L("Dateien im Explorer prüfen","Review files in Explorer"),"shell:Downloads");
Tool(L("Optionale Features","Optional features"),L("Windows-Komponenten verwalten","Manage Windows components"),"optionalfeatures.exe");RemoveApps();break;
case 4:SoftwareTabs(false);Software();break;
case 7:Energy();break;
case 5:More();
Tool(L("Windows-Sicherheit","Windows Security"),L("Virenscan und Schutzstatus","Virus scans and protection status"),"windowsdefender:");
Tool(L("Wiederherstellungspunkt","Restore point"),L("Computerschutz vor Reparaturen prüfen","Review System Protection before repairs"),"SystemPropertiesProtection.exe");
Tool(L("Systemdateien reparieren","Repair system files"),L("Geschützte Windows-Dateien prüfen und reparieren","Verify and repair protected Windows files"),"cmd.exe","/d /k sfc /scannow",true);
Tool(L("Windows-Abbild reparieren","Repair Windows image"),L("DISM kann Dateien von Windows Update herunterladen","DISM may download files from Windows Update"),"cmd.exe","/d /k DISM /Online /Cleanup-Image /RestoreHealth",true);
Tool(L("DNS-Cache leeren","Flush DNS cache"),L("Lokale Namensauflösung zurücksetzen","Reset local name resolution"),"cmd.exe","/d /k ipconfig /flushdns",true);
Tool(L("Netzwerk zurücksetzen","Reset network"),L("Öffnet die Windows-Einstellungen. Zurücksetzen kann VPN- und Adapterkonfigurationen entfernen.","Opens Windows Settings. Resetting can remove VPN and adapter settings."),"ms-settings:network-advancedsettings");
Tool(L("Netzwerk","Network"),L("Verbindung und Adapter prüfen","Check connectivity and adapters"),"ms-settings:network-status");
Tool(L("Task-Manager","Task Manager"),L("Prozesse und Auslastung","Processes and resource usage"),"Taskmgr.exe");
Tool(L("Ereignisanzeige","Event Viewer"),L("Fehlerprotokolle untersuchen","Review error logs"),"eventvwr.msc");
Tool(L("Systeminformationen","System Information"),L("Hardware und BIOS-Version","Hardware and BIOS version"),"msinfo32.exe");
Tool("Windows Update",L("Treiber und Systemupdates","Drivers and system updates"),"ms-settings:windowsupdate");
Tool(L("Diagnosedaten","Diagnostic data"),L("Feedback und optionale Datenübermittlung","Feedback and optional data collection"),"ms-settings:privacy-feedback");
Tool(L("Energiepläne","Power plans"),L("Verfügbare Pläne auswählen","Select an available plan"),"powercfg.cpl");break;
case 6:
var list=History();
if(list.Length==0)Row(L("Noch keine Änderungen","No changes yet"),L("Hier erscheinen deine Sicherungen nach dem Anwenden.","Backups appear here after you apply changes."));
foreach(string p in list){
var stamp=new DateTime(long.Parse(Path.GetFileNameWithoutExtension(p)),DateTimeKind.Utc).ToLocalTime();
string desc=string.Join("\n",File.ReadAllLines(p).Select(x=>{var a=x.Split('|');return D(int.Parse(a[0]))[0]+"   "+a[1]+" → "+a[2];}));
Row(stamp.ToString("g"),desc,p==list[0]?new UIElement[]{Btn(L("Rückgängig","Undo"),()=>{if(Ask(L("Letzte Sicherung wiederherstellen?","Restore the most recent backup?"))){Undo();Page(6);}},true)}:new UIElement[0]);}
Label(L("Installation","Installation"));
Row(L("Ashbyte entfernen","Remove Ashbyte"),L("Einstellungen bleiben aktiv. Bei Bedarf vorher rückgängig machen. Nach dem Schließen den geöffneten Ordner löschen.","Settings remain active. Undo first if needed. Delete the folder after closing."),Btn(L("Entfernen","Remove"),()=>{if(Ask(L("Startmenü-Eintrag entfernen, Ordner öffnen und Ashbyte schließen?","Remove the Start menu shortcut, open the folder and close Ashbyte?"))){Run(home);File.Delete(link);Close();}}));break;
}}
static string[] catalog={
"Webbrowser|Firefox:Mozilla.Firefox|Chrome:Google.Chrome|Brave:Brave.Brave|Opera:Opera.Opera|Vivaldi:Vivaldi.Vivaldi|Edge:Microsoft.Edge|LibreWolf:LibreWolf.LibreWolf|Zen Browser:Zen-Team.Zen-Browser|Floorp:Ablaze.Floorp",
"Kommunikation|Discord:Discord.Discord|Signal:OpenWhisperSystems.Signal|Telegram:Telegram.TelegramDesktop|Zoom:Zoom.Zoom|Thunderbird:Mozilla.Thunderbird|Teams:Microsoft.Teams|Slack:SlackTechnologies.Slack|Element:Element.Element|Viber:Rakuten.Viber",
"Musik und Video|VLC:VideoLAN.VLC|Spotify:Spotify.Spotify|Audacity:Audacity.Audacity|HandBrake:HandBrake.HandBrake|OBS Studio:OBSProject.OBSStudio|Kodi:XBMCFoundation.Kodi|Plex:Plex.Plex|Jellyfin Player:Jellyfin.JellyfinMediaPlayer|Kdenlive:KDE.Kdenlive",
"Büro und PDF|LibreOffice:TheDocumentFoundation.LibreOffice|SumatraPDF:SumatraPDF.SumatraPDF|PDF24 Creator:geeksoftwareGmbH.PDF24Creator|Obsidian:Obsidian.Obsidian|Joplin:Joplin.Joplin|ONLYOFFICE:ONLYOFFICE.DesktopEditors|Notion:Notion.Notion|Zotero:DigitalScholar.Zotero|Logseq:Logseq.Logseq",
"Bildbearbeitung|GIMP:GIMP.GIMP.3|Krita:KDE.Krita|Inkscape:Inkscape.Inkscape|Blender:BlenderFoundation.Blender|ShareX:ShareX.ShareX|Canva:Canva.Canva|Figma:Figma.Figma|darktable:darktable.darktable|digiKam:KDE.digiKam",
"Spiele|Steam:Valve.Steam|Epic Games:EpicGames.EpicGamesLauncher|GOG Galaxy:GOG.Galaxy|EA app:ElectronicArts.EADesktop|Ubisoft Connect:Ubisoft.Connect|Heroic:HeroicGamesLauncher.HeroicGamesLauncher|RetroArch:Libretro.RetroArch|Prism Launcher:PrismLauncher.PrismLauncher|Moonlight:MoonlightGameStreamingProject.Moonlight",
"Dateien|7-Zip:7zip.7zip|WinRAR:RARLab.WinRAR|PeaZip:Giorgiotani.Peazip|Everything:voidtools.Everything|WinDirStat:WinDirStat.WinDirStat|Double Commander:alexx2000.DoubleCommander|TreeSize Free:JAMSoftware.TreeSize.Free|qBittorrent:qBittorrent.qBittorrent|Transmission:Transmission.Transmission",

"Entwicklung|VS Code:Microsoft.VisualStudioCode|Git:Git.Git|Python 3.13:Python.Python.3.13|Node.js LTS:OpenJS.NodeJS.LTS|Notepad++:Notepad++.Notepad++|Docker Desktop:Docker.DockerDesktop|Postman:Postman.Postman|JetBrains Toolbox:JetBrains.Toolbox|GitHub Desktop:GitHub.GitHubDesktop",
"Systemwerkzeuge|PowerToys:Microsoft.PowerToys|Terminal:Microsoft.WindowsTerminal|CPU-Z:CPUID.CPU-Z|GPU-Z:TechPowerUp.GPU-Z|HWiNFO:REALiX.HWiNFO|PowerShell:Microsoft.PowerShell|VirtualBox:Oracle.VirtualBox|CrystalDiskInfo:CrystalDewWorld.CrystalDiskInfo|CrystalDiskMark:CrystalDewWorld.CrystalDiskMark",
"Cloud und Transfer|Dropbox:Dropbox.Dropbox|Google Drive:Google.GoogleDrive|OneDrive:Microsoft.OneDrive|WinSCP:WinSCP.WinSCP|Syncthing:Syncthing.Syncthing|Nextcloud:Nextcloud.NextcloudDesktop|LocalSend:LocalSend.LocalSend|Cyberduck:Iterate.Cyberduck|Synology Drive:Synology.DriveClient",
"Passwörter und VPN|KeePassXC:KeePassXCTeam.KeePassXC|Bitwarden:Bitwarden.Bitwarden|Proton VPN:Proton.ProtonVPN|WireGuard:WireGuard.WireGuard|Tailscale:Tailscale.Tailscale|1Password:AgileBits.1Password|Proton Pass:Proton.ProtonPass|KeePass:DominikReichl.KeePass|OpenVPN Connect:OpenVPNTechnologies.OpenVPNConnect",
"Sonstige Programme|Rufus:Rufus.Rufus|Calibre:calibre.calibre|Foxit PDF Reader:Foxit.FoxitReader|Paint.NET:dotPDN.PaintDotNet|PuTTY:PuTTY.PuTTY|Google Earth Pro:Google.EarthPro|FreeCAD:FreeCAD.FreeCAD|Cura:Ultimaker.Cura|balenaEtcher:Balena.Etcher"};
static string wing=FindWing();
Dictionary<string,string> chosen=new Dictionary<string,string>();
List<CheckBox> boxes=new List<CheckBox>();
TextBlock status;bool busy,stop;string report="";
async System.Threading.Tasks.Task Batch(bool upgrade){
if(busy||chosen.Count==0)return;
var jobs=chosen.ToArray();
if(!Ask((upgrade?L("Nur vorhandene Programme aktualisieren?","Only update installed apps?"):L("Installieren oder aktualisieren?","Install or update?"))+"\n\n"+string.Join(", ",jobs.Select(j=>j.Value))+L("\n\nAshbyte erstellt für Software keinen Wiederherstellungspunkt. WinGet öffnet für jedes Paket ein Terminal. Bitte Lizenzfragen dort beantworten. Kein automatisches Rückgängigmachen.","\n\nAshbyte does not create restore points for software. WinGet opens a terminal for each package. Review license prompts there. No automatic undo.")))return;
busy=true;stop=false;report="";int done=0;
try{foreach(var b in boxes)b.IsEnabled=false;foreach(var job in jobs){
if(stop){report+=L("Angehalten\n","Stopped\n");break;}
status.Text=(++done)+L(" von "," of ")+jobs.Length+"   "+job.Value;
int exit=test?Launch(job.Key,upgrade):await System.Threading.Tasks.Task.Run(()=>Launch(job.Key,upgrade));
report+=job.Value+(exit==0?L("   Erfolgreich","   Successful"):L("   Nicht ausgeführt oder fehlgeschlagen (0x","   Skipped or failed (0x")+exit.ToString("X8")+")")+"\n";
if(exit==0)chosen.Remove(job.Key);
}}
catch(Exception e){report+=L("WinGet konnte nicht gestartet werden. App Installer prüfen.\n","Could not launch WinGet. Check App Installer.\n")+e.Message;}
finally{busy=false;Page(4);if(autoCheck)Scan();scroll.ScrollToEnd();Info(L("Ergebnisse stehen unter der Softwareauswahl.","Results are below the software list."));}}
static readonly List<string> testLaunches=new List<string>();static int Launch(string id,bool upgrade){
if(!ValidId(id))throw new InvalidOperationException("WinGet ID");if(test){testLaunches.Add((upgrade?"upgrade ":"install ")+id);return id=="Mozilla.Firefox"?1:0;}
using(var p=Process.Start(new ProcessStartInfo(wing,(upgrade?"upgrade":"install")+" --source winget --exact --id "+id){UseShellExecute=false,CreateNoWindow=false,WorkingDirectory=Environment.SystemDirectory})){p.WaitForExit();return p.ExitCode;}}
static readonly Dictionary<string,System.Windows.Media.Imaging.BitmapImage> icons=new Dictionary<string,System.Windows.Media.Imaging.BitmapImage>();
static UIElement AppLabel(string id,string name){
System.Windows.Media.Imaging.BitmapImage source;
if(!icons.TryGetValue(id,out source)){
using(var stream=typeof(Ashbyte).Assembly.GetManifestResourceStream("App."+id+".png")){
source=new System.Windows.Media.Imaging.BitmapImage();
source.BeginInit();source.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
source.StreamSource=stream;source.DecodePixelWidth=48;source.EndInit();source.Freeze();
icons.Add(id,source);}}
var label=new StackPanel{Orientation=Orientation.Horizontal};
var image=new Image{Source=source,Width=19,Height=19,Stretch=Stretch.Uniform};
RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
bool contrast=dark&&(id=="GOG.Galaxy"||id=="EpicGames.EpicGamesLauncher"||id=="7zip.7zip"||id=="Tailscale.Tailscale"||id=="Inkscape.Inkscape"||id=="TheDocumentFoundation.LibreOffice");
label.Children.Add(new Border{Child=image,Background=contrast?Brushes.WhiteSmoke:Brushes.Transparent,CornerRadius=new CornerRadius(3),Margin=new Thickness(5,0,9,0)});
label.Children.Add(new TextBlock{Text=name,VerticalAlignment=VerticalAlignment.Center});
return label;}


void Software(){
boxes.Clear();status=T(chosen.Count+L(" ausgewählt"," selected"),15);var bar=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};
status.Margin=new Thickness(0,12,16,6);bar.Children.Add(status);
bar.Children.Add(Btn(L("Installieren","Install"),async ()=>await Batch(false),true));

bar.Children.Add(Btn(L("Auswahl löschen","Clear selection"),()=>{if(busy)return;foreach(var b in boxes)b.IsChecked=false;}));
bar.Children.Add(Btn(L("Anhalten","Stop"),()=>{if(busy){stop=true;status.Text=L("Stopp nach diesem Paket","Stopping after this package");}}));
footer.Child=bar;var search=new TextBox{Background=C("FFFFFF"),Foreground=C("202732"),CaretBrush=C("202732"),Padding=new Thickness(9,6,9,6),Margin=new Thickness(0,8,0,10),BorderBrush=C("C7CDD4"),ToolTip=L("Programme suchen","Search apps")};
var line=new DockPanel();var category=new ComboBox{Width=194,Padding=new Thickness(9,6,9,6),Margin=new Thickness(10,8,0,10),ItemsSource=new[]{L("Alle Kategorien","All categories")}.Concat(catalog.Select(g=>Translate(g.Split('|')[0]))).ToArray(),SelectedIndex=0};
DockPanel.SetDock(category,Dock.Right);line.Children.Add(category);var lbl=T(L("Suche   ","Search   "));lbl.VerticalAlignment=VerticalAlignment.Center;line.Children.Add(lbl);line.Children.Add(search);body.Children.Add(line);

var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};body.Children.Add(grid);
foreach(var group in catalog){
var items=group.Split('|');items[0]=Translate(items[0]);var stack=new StackPanel();stack.Children.Add(T(items[0],16,"2554A4"));

var panel=new Border{Child=stack,Background=C("FFFFFF"),Padding=new Thickness(13,8,6,9),Margin=new Thickness(3),BorderThickness=new Thickness(1),BorderBrush=C("DFE3EA"),CornerRadius=new CornerRadius(5)};grid.Children.Add(panel);
foreach(string item in items.Skip(1)){
string name=item.Split(':')[0],id=item.Split(':')[1];
var box=new CheckBox{Content=AppLabel(id,name),VerticalContentAlignment=VerticalAlignment.Center,Foreground=C("202732"),ToolTip=id,Margin=new Thickness(0,4,0,4),IsChecked=chosen.ContainsKey(id),Tag=id};
System.Windows.Automation.AutomationProperties.SetName(box,name);box.Checked+=(o,e)=>{chosen[id]=name;status.Text=chosen.Count+L(" ausgewählt"," selected");};
box.Unchecked+=(o,e)=>{chosen.Remove(id);status.Text=chosen.Count+L(" ausgewählt"," selected");};
boxes.Add(box);stack.Children.Add(box);}
Action filter=()=>{bool any=false;foreach(var b in stack.Children.OfType<CheckBox>()){bool show=(category.SelectedIndex==0||items[0]==(string)category.SelectedItem)&&(System.Windows.Automation.AutomationProperties.GetName(b)+" "+items[0]).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0;any|=show;b.Visibility=show?Visibility.Visible:Visibility.Collapsed;}panel.Visibility=any?Visibility.Visible:Visibility.Collapsed;};search.TextChanged+=(o,e)=>filter();category.SelectionChanged+=(o,e)=>filter();
}
var empty=T(L("Keine Treffer. Prüfe Suchbegriff und Kategorie.","No matches. Check search and category."));empty.Visibility=Visibility.Collapsed;body.Children.Add(empty);Action refresh=()=>{empty.Visibility=boxes.Any(b=>b.Visibility==Visibility.Visible)?Visibility.Collapsed:Visibility.Visible;};search.TextChanged+=(o,e)=>refresh();category.SelectionChanged+=(o,e)=>refresh();if(report!="")Row(L("Letzter Durchlauf","Last run"),report);
Tool("Microsoft App Installer",L("WinGet installieren oder aktualisieren","Install or update WinGet"),"ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1");}

static string PS=Sys(@"WindowsPowerShell\v1.0\powershell.exe");
void Script(string title,string hint,string command,bool admin=false){
Row(title,hint,Btn(L("Starten","Start"),()=>{if(Ask(title+"?\n"+hint))Run(PS,"-NoProfile -NoExit -Command \""+command+"\"",admin);}));}
void Energy(){
Label(L("Energiepläne","Power plans"));
foreach(string entry in new[]{"Ausbalanciert|SCHEME_BALANCED","Energiesparen|SCHEME_MAX","Höchstleistung|SCHEME_MIN"}){
var d=entry.Split('|');Script(Translate(d[0]),L("Wechselt den aktiven Plan, falls auf diesem Gerät verfügbar.","Switches the active power plan if available."),@"powercfg /setactive "+d[1]+"; powercfg /getactivescheme");}
Script(L("Ultimative Leistung","Ultimate performance"),L("Erstellt den Plan bei Bedarf und aktiviert ihn. Erhöhter Stromverbrauch möglich. Nur auf unterstützten PCs.","Creates the plan if needed and activates it. May use more power. Supported PCs only."),
"$id='367afba1-03cb-4104-8269-5be5eceb2bc8'; if(-not (powercfg /list | Select-String $id)){powercfg /duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61 $id}; powercfg /setactive $id; powercfg /getactivescheme",true);
Script(L("Akkubericht","Battery report"),L("Speichert oder ersetzt den Bericht im Ashbyte-Ordner und öffnet ihn im Browser.","Saves or replaces the report in the application folder and opens it in your browser."),"$p=Join-Path $env:LOCALAPPDATA 'Ashbyte\\Akku.html'; powercfg /batteryreport /output $p; if($LASTEXITCODE -eq 0){Invoke-Item $p}");
Tool(L("Energieoptionen","Power options"),L("Aktiven Plan prüfen und weitere Pläne verwalten","Check the current plan and manage other plans"),"powercfg.cpl");
Label(L("Anwendungen nach Speicherbedarf","Apps by memory usage"));
Row(L("Aktive Fenster","Active windows"),L("Arbeitsspeicher je Prozess, Momentaufnahme. Schließen sendet eine normale Schließanfrage.","Memory per process. Close sends a normal close request."),Btn(L("Aktualisieren","Refresh"),()=>Page(7)));
var apps=new List<Tuple<long,string,Process>>();
int self=Process.GetCurrentProcess().Id;foreach(var proc in Process.GetProcesses()){
try{if(proc.Id!=self&&proc.MainWindowHandle!=IntPtr.Zero&&proc.ProcessName.ToLowerInvariant()!="explorer"){apps.Add(Tuple.Create(proc.WorkingSet64,proc.ProcessName,proc));continue;}}catch{}proc.Dispose();}
foreach(var a in apps.OrderByDescending(x=>x.Item1).Take(15)){
var proc=a.Item3;Row(a.Item2,(a.Item1>>20)+" MB",Btn(L("Schließen","Close"),()=>{if(Ask(a.Item2+L(" schließen? Bitte vorher Arbeit speichern."," – close? Save your work first."))&&!proc.CloseMainWindow())Info(L("Fenster nicht erreichbar.","Window unavailable."));}));}}
void RemoveApps(){
Label(L("Vorinstallierte Apps","Built-in apps"));
foreach(var entry in new[]{"Cortana|Microsoft.549981C3F5F10","Clipchamp|Clipchamp.Clipchamp","Solitaire|Microsoft.MicrosoftSolitaireCollection","Nachrichten|Microsoft.BingNews","Wetter|Microsoft.BingWeather","Feedback-Hub|Microsoft.WindowsFeedbackHub","Erste Schritte|Microsoft.Getstarted","Karten|Microsoft.WindowsMaps","Personen|Microsoft.People","Xbox|Microsoft.GamingApp","Skype|Microsoft.SkypeApp","3D-Viewer|Microsoft.Microsoft3DViewer"}){
string name=Translate(entry.Split('|')[0]),id=entry.Split('|')[1];
Row(name,id,Btn(L("Entfernen","Remove"),()=>{if(Ask(name+L(" für dieses Konto entfernen? Lokale App-Daten können verloren gehen. Keine Sicherung. Zum Wiederinstallieren ggf. Microsoft Store verwenden."," – remove for this account? Local app data may be lost. No backup. Reinstall via Microsoft Store if available.")))Run(PS,"-NoProfile -NoExit -Command \"$a=Get-AppxPackage -Name '"+id+"'; if($a){$a | Remove-AppxPackage -ErrorAction Stop; 'Entfernt'}else{'Nicht installiert'}\"");}));}}
void More(){
Label(L("Schutz und Wartung","Security and maintenance"));
Script(L("Defender-Schnellscan","Defender quick scan"),L("Startet Microsoft Defender, sofern aktiv.","Runs Microsoft Defender if enabled."),"Start-MpScan -ScanType QuickScan",true);
Script(L("Vollständiger Virenscan","Full virus scan"),L("Kann mehrere Stunden dauern.","May take several hours."),"Start-MpScan -ScanType FullScan",true);
Tool(L("Offlineprüfung","Offline scan"),L("Unter Scanoptionen die Microsoft Defender Offlineüberprüfung wählen. Windows startet dabei neu.","Choose Microsoft Defender Offline under Scan options. Windows will restart."),"windowsdefender://threat/");
Tool(L("Firmware und Treiber","Firmware and drivers"),L("Optionale Updates prüfen. Firmware nur passend zum Gerätemodell installieren.","Review optional updates. Install firmware only for the correct device model."),"ms-settings:windowsupdate-optionalupdates");
Tool(L("Zuverlässigkeitsverlauf","Reliability Monitor"),L("Abstürze und Updates nach Datum","Crashes and updates by date"),"perfmon.exe","/rel");
Tool(L("Erweiterte Systemeinstellungen","Advanced system settings"),L("Visuelle Effekte und virtueller Arbeitsspeicher","Visual effects and virtual memory"),"SystemPropertiesAdvanced.exe");
Tool(L("Netzwerkadapter","Network adapters"),L("Verbindungen verwalten","Manage connections"),"ncpa.cpl");
Script(L("Netzwerkdiagnose","Network diagnostics"),L("Zeigt Adapter, DNS und Standardgateway an.","Displays adapters, DNS and default gateway."),"Get-NetIPConfiguration; Get-DnsClientServerAddress");
Script(L("Windows-Komponentenspeicher bereinigen","Clean up Windows component store"),L("Entfernt ersetzte Komponenten. Kein Ashbyte-Rückgängig.","Removes superseded components. No profile undo."),"DISM.exe /Online /Cleanup-Image /StartComponentCleanup",true);
Tool(L("Systemsteuerung","Control Panel"),L("Klassische Einstellungen","Classic settings"),"control.exe");}
void Capture(string path){
var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)ContentRoot.ActualWidth,(int)ContentRoot.ActualHeight,96,96,PixelFormats.Pbgra32);
bmp.Render(ContentRoot);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var f=File.Create(path))enc.Save(f);}
FrameworkElement ContentRoot{get{return (FrameworkElement)Content;}}
}
