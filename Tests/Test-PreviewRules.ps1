$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$test = Join-Path ([IO.Path]::GetTempPath()) ('ChudOS-preview-rules-' + [Guid]::NewGuid().ToString('N'))
dotnet new console --framework net8.0 --no-restore --output $test | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not create rules test project' }
$project = Get-ChildItem -LiteralPath $test -Filter '*.csproj' | Select-Object -First 1
$source = [Security.SecurityElement]::Escape((Join-Path $root 'Mods\Preview\BoardRules.cs'))
$xml = Get-Content -LiteralPath $project.FullName -Raw
$xml = $xml.Replace('</Project>', '<ItemGroup><Compile Include="' + $source + '" Link="BoardRules.cs" /></ItemGroup></Project>')
foreach ($relative in @('Libraries\CompanionProtocol.cs','Mods\Preview\RoomBoardState.cs','Mods\Preview\Arithmetic.cs','Mods\Preview\WaveCheck.cs','Mods\Preview\ContrastMath.cs')) {
    $linked = [Security.SecurityElement]::Escape((Join-Path $root $relative))
    $xml = $xml.Replace('</Project>', '<ItemGroup><Compile Include="' + $linked + '" /></ItemGroup></Project>')
}
Set-Content -LiteralPath $project.FullName -Value $xml
$program = @'
using ChudOS.Mods.Preview;
int tests=0;
void Check(bool condition,string name){tests++;if(!condition)throw new Exception(name);}
var b=new BoardRules();
b.Reset("Connect Four");
foreach(int column in new[]{0,1,0,1,0,1,0})Check(b.Choose(column),"legal alternating drop");
Check(b.Winner==1,"vertical four wins");Check(!b.Choose(2),"game end rejects extra move");
b.Reset("Connect Four");foreach(int column in new[]{0,0,1,1,2,2,3})b.Choose(column);
Check(b.Winner==1,"horizontal four wins");
b.Reset("Connect Four");for(int i=0;i<6;i++)b.Choose(0);Check(!b.Choose(0),"full column rejected");
b.Reset("Reversi");Check(!b.Choose(0),"non-flipping move rejected");Check(b.Choose(20),"opening flip accepted");Check(b.Cells[28]==1,"opponent disc flipped");Check(b.Turn==2,"turn advances");
b.Reset("Minesweeper");Check(b.Choose(0,true),"flag allowed");Check(!b.Choose(0),"flag blocks reveal");b.Choose(0,true);Check(b.Choose(0),"first reveal accepted");Check(b.Cells[0]!=-1&&b.Revealed[0],"first reveal safe");Check(b.Cells.Count(x=>x==-1)==10,"exact mine count");
for(int seed=0;seed<32;seed++){b.Reset("Minesweeper");b.Choose(seed);Check(b.Cells[seed]>=0,"safe first reveal for varied cell");for(int i=0;i<64;i++)if(b.Cells[i]!=-1)b.Choose(i);Check(b.Winner==1,"all safe cells win");}
b.Reset("Sliding Tile Puzzle");Check(b.Cells.Take(16).OrderBy(x=>x).SequenceEqual(Enumerable.Range(0,16)),"sliding tile permutation preserved");
int empty=Array.IndexOf(b.Cells,0,0,16);int near=empty%4>0?empty-1:empty+1;Check(b.Choose(near),"adjacent slide accepted");Check(!b.Choose(63),"out of board slide rejected");
b.Reset("Disc Stack Puzzle");
foreach(var move in new[]{(0,2),(0,1),(2,1),(0,2),(1,0),(1,2),(0,2)}){Check(b.Choose(move.Item1),"peg source");Check(b.Choose(move.Item2),"legal peg destination");}
Check(b.Winner==1&&b.Moves==7,"three-disc optimal solve");
b.Reset("Disc Stack Puzzle");b.Choose(0);b.Choose(2);b.Choose(0);Check(!b.Choose(2),"large disc cannot cover small");
b.Reset("Checkers");Check(b.Choose(40),"select own checker");Check(b.Choose(33),"legal diagonal step");Check(b.Turn==2,"checker turn advances");
b.Reset("Checkers");Array.Clear(b.Cells);b.Cells[40]=1;b.Cells[33]=2;b.Cells[19]=2;b.Cells[1]=2;
b.Choose(40);Check(!b.Choose(49),"backward non-king move rejected");Check(b.Choose(26),"capture accepted");Check(b.Cells[33]==0,"jump removes captured piece");Check(b.Turn==1,"chain capture keeps turn");Check(b.Choose(12),"second chain capture");Check(b.Cells[19]==0,"chain removes second piece");
b.Reset("Checkers");Array.Clear(b.Cells);b.Cells[17]=1;b.Cells[10]=2;b.Cells[49]=1;b.Cells[1]=2;b.Choose(49);Check(!b.Choose(40),"mandatory capture blocks other simple move");
b.Reset("Chess Tactics");Check(!b.Choose(0),"cannot select opponent king");Check(b.Choose(55),"select white rook");Check(!b.Choose(46),"diagonal rook move rejected");Check(b.Choose(15),"capture h7 solves authored tactic");Check(b.Winner==1,"tactic completion");
Check(!b.Choose(-1)&&!b.Choose(64),"invalid indices rejected");
var room=new RoomBoardState{Expires=150,Session=Guid.NewGuid().ToString("N")};
Check(room.Valid(100),"valid room board");room.Expires=double.NaN;Check(!room.Valid(100),"NaN expiry rejected");room.Expires=150;room.Start=double.PositiveInfinity;Check(!room.Valid(100),"infinite start rejected");room.Start=0;
room.Rows.Add("<size=9999>bad</size>");Check(!room.Valid(100),"rich-text injection rejected");room.Rows.Clear();room.Rows.Add("line\nbreak");Check(!room.Valid(100),"control characters rejected");room.Rows.Clear();
room.Rows.Add(new string('a',97));Check(!room.Valid(100),"oversized row rejected");room.Rows.Clear();for(int i=0;i<33;i++)room.Rows.Add("row");Check(!room.Valid(100),"row cap");room.Rows.Clear();
room.Choices[-1]=0;Check(!room.Valid(100),"negative actor key rejected");room.Choices.Clear();room.Choices[1]=32;Check(!room.Valid(100),"choice range");room.Choices.Clear();room.Turn=33;Check(!room.Valid(100),"turn cap");room.Turn=0;
room.Version=2;Check(!room.Valid(100),"unsupported wire version");room.Version=1;room.Expires=99;Check(!room.Valid(100),"expired board rejected");room.Expires=1001;Check(!room.Valid(100),"excessively future expiry rejected");
Check(Arithmetic.Evaluate("(1+2)*3")==9,"arithmetic grouping");Check(Arithmetic.Evaluate("2+3*4")==14,"multiplication precedence");Check(Arithmetic.Evaluate("-2--3")==1,"unary sign");Check(Math.Abs(Arithmetic.Evaluate(" 1.5 / .5 ")-3)<1e-9,"decimal parsing");
foreach(string invalid in new[]{"","1/0","0/0","1+","1 2","1e3","System.IO.File.Delete(1)",new string('(',129)}){bool rejected=false;try{Arithmetic.Evaluate(invalid);}catch(FormatException){rejected=true;}Check(rejected,"invalid expression rejected: "+invalid);}
byte[] Wave(int channels=1,int bits=16,int alignment=2,uint dataSize=4){using var m=new MemoryStream();using var w=new BinaryWriter(m);w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36u+dataSize);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16u);w.Write((ushort)1);w.Write((ushort)channels);w.Write(44100u);w.Write((uint)(44100*alignment));w.Write((ushort)alignment);w.Write((ushort)bits);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(dataSize);w.Write(new byte[dataSize]);return m.ToArray();}
Check(WaveCheck.Validate(new MemoryStream(Wave())).Contains("44100"),"PCM WAV accepted");
Check(WaveCheck.Validate(new MemoryStream(Wave(2,16,4,8))).Contains("2 channels"),"stereo WAV accepted");
foreach(byte[] invalid in new[]{new byte[44],Wave(0),Wave(1,12),Wave(1,16,0),Wave(1,16,2,3),Wave()[..43]}){bool rejected=false;try{WaveCheck.Validate(new MemoryStream(invalid));}catch(FormatException){rejected=true;}Check(rejected,"invalid WAV rejected");}
room.Expires=150;room.Points.Add(new[]{float.NaN,0,0});Check(!room.Valid(100),"non-finite checkpoint rejected");room.Points.Clear();room.Points.Add(new[]{0f,0f,0f});Check(room.Valid(100),"bounded checkpoint accepted");room.Session="not-a-guid";Check(!room.Valid(100),"invalid board session rejected");
Check(Math.Abs(ContrastMath.Ratio(1,1,1,0,0,0)-21)<1e-8,"white/black contrast 21:1");Check(Math.Abs(ContrastMath.Ratio(.5,.5,.5,.5,.5,.5)-1)<1e-8,"identical color contrast 1:1");Check(Math.Abs(ContrastMath.Ratio(1,0,0,0,1,0)-ContrastMath.Ratio(0,1,0,1,0,0))<1e-8,"contrast symmetric");
Console.WriteLine($"{tests} preview rule checks passed.");
'@
Set-Content -LiteralPath (Join-Path $test 'Program.cs') -Value $program
dotnet run --project $project.FullName -c Release
if ($LASTEXITCODE -ne 0) { throw 'Preview rules failed' }
