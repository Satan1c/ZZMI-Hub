using ZZMI_Hub.Core.Updates;

const string CrashSwitch = "crash";
const string BeginCommand = "begin";

if (args is [BeginCommand, var program])
{
	using var swap = ProgramSwap.Begin(new ProgramFiles(program));

	return RunUntilInputEnds();
}

var files = new ProgramFiles(Environment.ProcessPath!);
var update = RunningProgram.Current.Update;
if (update is null)
	return RunUntilInputEnds();
if (File.Exists(Path.Combine(files.Folder, CrashSwitch)))
	return 1;

StartedProgram.Confirm(files, update);
StartedProgram.RemoveLeftovers(files, update);

return 0;

static int RunUntilInputEnds()
{
	Console.WriteLine("running");
	Console.In.ReadToEnd();

	return 0;
}
