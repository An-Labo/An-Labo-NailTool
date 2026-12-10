using System.Collections.Generic;
using Newtonsoft.Json;

#nullable enable

namespace world.anlabo.mdnailtool.Editor.Entity
{
	/// <summary>
	/// nailDesignGroup.json の1件。AdventNails のように、1つの商品に入る複数のネイルを1枚のサムネにまとめる。
	/// 収録ネイルは nailDesign.json の個別のデザインのまま残し、ここでは名前を並べるだけ。
	/// </summary>
	[JsonObject]
	public class NailDesignGroup
	{
		// json のキー。読み込み時に入れる
		[JsonIgnore]
		public string GroupName { get; set; } = "";

		// ネイルラボだけが読む
		[JsonProperty("webSlug")]
		public string? WebSlug { get; set; }

		[JsonProperty("displayNames")]
		public IReadOnlyDictionary<string, string>? DisplayNames { get; set; }

		[JsonProperty("url")]
		public string? Url { get; set; }

		[JsonProperty("thumbnailGUID")]
		public string? ThumbnailGUID { get; set; }

		// nailDesign.json に発売日が無いため、バリアントの欄はこの順で並べる
		[JsonProperty("members")]
		public List<string> Members { get; set; } = new();

		// ネイルラボだけが読む（url が違うのにセットに入る物）
		[JsonProperty("extraMembers")]
		public List<string>? ExtraMembers { get; set; }
	}
}
