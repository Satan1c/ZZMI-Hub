using System.Globalization;

namespace ZZMI_Hub.Tests.Game.Evaluation;

internal sealed class CommandRunner
{
	private const string DrawType = "DRAW_TYPE";
	private const int Skinning = 1;
	private const int Rendering = 2;

	private const string SkinList = "CommandListSkinTexture";
	private const int SingleTriangle = 3;
	private static readonly string[] Settings = ["hash", "match_", "filter_index", "override_", "allow_duplicate_hash", "namespace", "type", "format", "stride", "blend", "alpha", "cull", "depth_", "stencil_"];

	private readonly ModSections _mod;
	private readonly Resources _resources;
	private readonly Dictionary<string, double> _variables;
	private readonly HandedTextures[] _families = HandedTextures.Families();
	private readonly TextureFilters _filters;
	private readonly HashSet<int> _checking = [];
	private readonly HashSet<ModSection> _running = [];
	private SortedDictionary<string, string> _bound = new(StringComparer.OrdinalIgnoreCase);
	private (string Value, string Space)? _indices;
	private List<Draw> _draws = [];
	private GameComponent _component = null!;
	private GamePart? _part;
	private bool _skipped;
	private bool _indexBufferChecked;

	public CommandRunner(ModSections mod, IReadOnlyDictionary<string, double> variables)
	{
		_mod = mod;
		_resources = new Resources(mod);
		_filters = new TextureFilters(mod);
		_variables = new Dictionary<string, double>(variables, StringComparer.OrdinalIgnoreCase);
	}

	public void BeginSkinning(GameComponent component)
	{
		_bound.Clear();
		_component = component;
		Begin(Skinning, null);
	}

	public void BeginPart(GameComponent component, GamePart part)
	{
		foreach (var register in _bound.Keys.Where(r => !r.Equals("vb1", StringComparison.OrdinalIgnoreCase) && !r.Equals("vb2", StringComparison.OrdinalIgnoreCase)).ToList())
			_bound.Remove(register);

		_component = component;
		Begin(Rendering, part);
		_variables["first_index"] = part.First;
		_variables["index_count"] = part.Count;
	}

	public List<Draw> End()
	{
		if (!_skipped)
			Record(Draw.OfTheGame);

		return _draws;
	}

	public void RunOverrides(IEnumerable<ModSection> overrides)
	{
		foreach (var section in overrides.Where(Matches))
			Run(section, null);
	}

	public void CheckIndexBuffer()
	{
		if (_indexBufferChecked || _part is null)
			return;

		_indexBufferChecked = true;
		RunOverrides(_mod.Overrides(_component.Hashes.Ib));
	}

	private void Begin(int drawType, GamePart? part)
	{
		_variables[DrawType] = drawType;
		_part = part;
		_indices = null;
		_draws = [];
		_skipped = false;
		_indexBufferChecked = false;
		_filters.Begin();
	}

	private bool Matches(ModSection section) =>
		Fits(section.Setting("match_first_index"), _part?.First) && Fits(section.Setting("match_index_count"), _part?.Count);

	private static bool Fits(string? setting, int? value) => setting is null || int.Parse(setting, CultureInfo.InvariantCulture) == value;

	private void Run(ModSection section, int? register)
	{
		if (!_running.Add(section))
			return;

		var conditions = new Conditions(_variables);

		foreach (var line in section.Lines)
		{
			if (!conditions.Take(line) && conditions.AreMet && line.Split('=', 2, StringSplitOptions.TrimEntries) is [var key, var value])
				Execute(section, WithoutStage(key), value, register);
		}

		_running.Remove(section);
	}

	private static string WithoutStage(string key) => key.StartsWith("pre ", StringComparison.OrdinalIgnoreCase) ? key[4..].Trim() : key;

	private void Execute(ModSection section, string key, string value, int? register)
	{
		switch (key.ToLowerInvariant())
		{
			case "run":
				Call(value, section, register);
				break;

			case "handling":
				_skipped |= value.Equals("skip", StringComparison.OrdinalIgnoreCase);
				break;

			case "checktextureoverride":
				Check(value);
				break;

			case "draw" or "drawindexed":
				DrawMesh(section, key.ToLowerInvariant(), value);
				break;

			case "this" when register is not null:
				Bind($"ps-t{register}", value, section);
				break;

			case var name when name.StartsWith('$') || name.StartsWith("local $", StringComparison.Ordinal):
				_variables[key.Split('$', '\\')[^1]] = Conditions.Value(value, _variables);
				break;

			case var name when TextureFilters.IsRegister(name):
				foreach (var found in _filters.Registers(key, section.Space, _part, _bound).ToList())
					Bind(found, value, section);

				break;

			case var name when IsRegister(name):
				Bind(name, value, section);
				break;

			case var name when Array.Find(_families, f => f.Has(name)) is { } family:
				if (_resources.Shown(value, section.Space) is { } shown)
					family.Hand(key, shown);

				break;

			case var name when !name.StartsWith("post ", StringComparison.Ordinal) && !Settings.Any(name.StartsWith):
				throw new InvalidOperationException($"The evaluation of draws does not know the line '{key} = {value}'.");
		}
	}

	private static bool IsRegister(string key) => key is "ib" || key.StartsWith("vb", StringComparison.Ordinal) || key.StartsWith("ps-t", StringComparison.Ordinal);

	private void Bind(string register, string value, ModSection section)
	{
		if (_resources.Shown(value, section.Space) is not { } shown)
			return;

		_bound[register] = shown;
		if (register == "ib")
			_indices = (value, section.Space);
	}

	private void Call(string list, ModSection caller, int? register)
	{
		if (_mod.Find(list, caller.Space) is { } section)
			Run(section, register);
		else if (FadedDraw.IsTtl(list))
			DrawFaded();
		else if (_filters.Run(list, _bound))
			return;
		else if (list.Equals(SkinList, StringComparison.OrdinalIgnoreCase))
			CheckMainTextures();
		else if (Array.Find(_families, f => f.IsList(list)) is { } family && _part is not null)
			family.BindTo(_part, _bound);
		else
			_bound["run"] = list;
	}

	private void CheckMainTextures()
	{
		foreach (var register in MainTextures.Slots.Keys)
			CheckTexture(register);
	}

	private void Check(string target)
	{
		if (target.StartsWith("ps-t", StringComparison.OrdinalIgnoreCase))
			CheckTexture(int.Parse(target[4..], CultureInfo.InvariantCulture));
		else if (target.Equals("ib", StringComparison.OrdinalIgnoreCase))
			CheckIndexBuffer();
	}

	private void CheckTexture(int register)
	{
		var key = $"ps-t{register}";
		if (_part?.Textures.GetValueOrDefault(register) is not { } texture || _bound.ContainsKey(key) || !_checking.Add(register))
			return;

		foreach (var section in _mod.Overrides(texture.Hash))
			Run(section, register);

		_checking.Remove(register);
		if (texture.Slot == MainTextures.NormalMap)
			_bound[key] = Resources.FlatNormal;
	}

	private void DrawFaded()
	{
		(_bound[FadedDraw.Alpha], var arguments) = FadedDraw.TakeTtl(_variables);
		Record($"drawindexed {arguments}");
		_bound.Remove(FadedDraw.Alpha);
	}

	private void DrawMesh(ModSection section, string command, string arguments)
	{
		if (command == "draw")
		{
			Record($"draw {arguments.Replace(" ", "", StringComparison.Ordinal)}");
			return;
		}

		if (FadedDraw.AlphaOf(section) is { } alpha)
			_bound[FadedDraw.Alpha] = alpha;

		var count = arguments == "auto" ? Indices() : int.Parse(arguments.Split(',')[0], CultureInfo.InvariantCulture);
		if (count is null or > SingleTriangle)
			Record($"drawindexed {(arguments == "auto" ? count?.ToString(CultureInfo.InvariantCulture) + ",0,0" : arguments.Replace(" ", "", StringComparison.Ordinal))}");

		_bound.Remove(FadedDraw.Alpha);
	}

	private int? Indices() => _indices is var (value, space) ? _resources.IndexCount(value, space) : null;

	private void Record(string command) => _draws.Add(new Draw(command, new SortedDictionary<string, string>(_bound, StringComparer.OrdinalIgnoreCase)));
}
