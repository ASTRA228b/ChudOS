$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('ChudOS-protocol-tests-' + [Guid]::NewGuid().ToString('N'))
dotnet new console --framework net8.0 --no-restore --output $testRoot | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not create the isolated protocol test project.' }
$project = Get-ChildItem -LiteralPath $testRoot -Filter '*.csproj' | Select-Object -First 1
$source = [Security.SecurityElement]::Escape((Join-Path $projectRoot 'Libraries\CompanionProtocol.cs'))
$xml = Get-Content -LiteralPath $project.FullName -Raw
$xml = $xml.Replace('</Project>', ('<ItemGroup><Compile Include="' + $source + '" Link="CompanionProtocol.cs" /></ItemGroup></Project>'))
Set-Content -LiteralPath $project.FullName -Value $xml
$program = @'
using ChudOS.Libraries;
int checks = 0;
void Check(bool condition, string name) { checks++; if (!condition) throw new Exception(name); }
Check(CompanionProtocol.Newer(11,10), "increasing sequence");
Check(!CompanionProtocol.Newer(10,10), "duplicate sequence");
Check(!CompanionProtocol.Newer(9,10), "old sequence");
Check(CompanionProtocol.Newer(int.MinValue,int.MaxValue), "sequence wrap");
Check(!CompanionProtocol.Newer(int.MaxValue,int.MinValue), "old wrapped sequence");
Check(CompanionProtocol.Text("<color=red>Hi</color>\nthere",30)=="Hithere", "strip rich text");
Check(CompanionProtocol.Text("abcdef",3)=="abc", "text cap");
Check(CompanionProtocol.Text(null,4)=="", "null text");
Check(CompanionProtocol.Text("test",0)=="", "zero limit");
Check(CompanionProtocol.Page("Main",new[]{"Test"},1), "valid page");
Check(!CompanionProtocol.Page(null,new[]{"Test"},1), "null category");
Check(!CompanionProtocol.Page(new string('x',49),new[]{"Test"},1), "category cap");
Check(!CompanionProtocol.Page("Main",new string[9],0), "button count cap");
Check(!CompanionProtocol.Page("Main",new[]{new string('x',49)},0), "button text cap");
Check(!CompanionProtocol.Page("Main",new string[1],0), "null button");
Check(!CompanionProtocol.Page("Main",new[]{"Test"},256), "mask cap");
Check(!CompanionProtocol.Page("Main",new[]{"Test"},-1), "negative mask");
var pose=new float[]{0,0,0,0,0,0,1,1,1};
Check(CompanionProtocol.Pose(pose,2), "valid pose");
Check(!CompanionProtocol.Pose(null,2), "null pose");
Check(!CompanionProtocol.Pose(new float[8],2), "truncated pose");
for(int i=0;i<9;i++) {
 var bad=(float[])pose.Clone(); bad[i]=float.NaN;
 Check(!CompanionProtocol.Pose(bad,2), "NaN pose");
 bad[i]=float.PositiveInfinity;
 Check(!CompanionProtocol.Pose(bad,2), "infinite pose");
}
pose[6]=0; Check(!CompanionProtocol.Pose(pose,2), "zero scale");
pose[6]=1; pose[0]=3; Check(!CompanionProtocol.Pose(pose,2), "offset cap");
Console.WriteLine($"{checks} protocol checks passed.");
'@
Set-Content -LiteralPath (Join-Path $testRoot 'Program.cs') -Value $program
dotnet run --project $project.FullName -c Release
if ($LASTEXITCODE -ne 0) { throw 'Companion protocol tests failed.' }
