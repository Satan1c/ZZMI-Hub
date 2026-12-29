using System.Text.Json.Serialization;

namespace ZZMI_Hub.Core.Settings;

[JsonConverter(typeof(DataSourceConverter))]
public enum DataSource
{
	Release,
	GitHub,
	LocalClone,
}
