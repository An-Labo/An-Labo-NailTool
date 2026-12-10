using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using world.anlabo.mdnailtool.Editor.Entity;
using world.anlabo.mdnailtool.Editor.NailDesigns;

#nullable enable

namespace world.anlabo.mdnailtool.Editor.Model
{
	/// <summary>
	/// nailDesignGroup.json を読み込むユーティリティ。
	/// DBBase を経由せず直接ロードし、ファイル単位でキャッシュする。
	/// </summary>
	internal static class DBNailDesignGroup
	{
		private static Dictionary<string, NailDesignGroup>? _cached;

		internal static IReadOnlyDictionary<string, NailDesignGroup> Load()
		{
			if (_cached != null) return _cached;

			TextAsset? textAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(MDNailToolDefines.DB_NAIL_DESIGN_GROUP_FILE_PATH);
			// ファイルが無ければまとめ無し
			_cached = textAsset == null
				? new Dictionary<string, NailDesignGroup>()
				: JsonConvert.DeserializeObject<Dictionary<string, NailDesignGroup>>(textAsset.text) ?? new Dictionary<string, NailDesignGroup>();
			foreach (KeyValuePair<string, NailDesignGroup> pair in _cached) pair.Value.GroupName = pair.Key;
			return _cached;
		}

		internal static NailDesignGroup? Find(string? groupName)
		{
			if (string.IsNullOrEmpty(groupName)) return null;
			return Load().TryGetValue(groupName!, out NailDesignGroup? group) ? group : null;
		}

		internal static IEnumerable<NailDesign> FindMembers(DBNailDesign db, NailDesignGroup group)
		{
			foreach (string member in group.Members)
			{
				NailDesign? design = db.FindNailDesignByDesignName(member);
				if (design != null) yield return design;
			}
		}

		internal static List<NailDesign> FindInstalledMembers(DBNailDesign db, NailDesignGroup group)
		{
			return FindMembers(db, group).Where(d => INailProcessor.IsInstalledDesign(d.DesignName)).ToList();
		}

		internal static string DisplayOf(NailDesignGroup group, string langKey)
		{
			return group.DisplayNames?.GetValueOrDefault(langKey, group.GroupName) ?? group.GroupName;
		}

		/// <summary>
		/// 一覧・検索に個別のネイルと同じ形で並べるための、まとめの1件分。
		/// 新着順で収録ネイルの最新の隣に来るよう、並び順は収録ネイルの最大を使う。
		/// </summary>
		internal static IEnumerable<NailDesign> CreateListEntries(DBNailDesign db)
		{
			foreach (NailDesignGroup group in Load().Values)
			{
				List<NailDesign> members = FindMembers(db, group).ToList();
				if (members.Count == 0) continue;
				yield return new NailDesign
				{
					Id = members.Max(d => d.Id),
					SortOrder = members.Max(d => d.EffectiveSortOrder),
					DesignName = group.GroupName,
					ThumbnailGUID = group.ThumbnailGUID,
					DisplayNames = group.DisplayNames,
					Url = group.Url,
					Tag = members.SelectMany(d => d.Tag ?? System.Array.Empty<string>()).Distinct().ToArray(),
					TagColor = members.SelectMany(d => d.TagColor ?? System.Array.Empty<string>()).Distinct().ToArray(),
					SubTags = members.SelectMany(d => d.SubTags ?? System.Array.Empty<string>()).Distinct().ToArray(),
					ColorVariation = new Dictionary<string, NailColorVariation>(),
				};
			}
		}

		// まとめは収録ネイルのどれかを持っていれば押せる
		internal static bool IsInstalledListEntry(DBNailDesign db, NailDesign entry)
		{
			NailDesignGroup? group = Find(entry.DesignName);
			return group != null ? FindInstalledMembers(db, group).Count > 0 : db.IsInstalledDesignGroup(entry);
		}

		// まとめと同じ url の収録ネイルは、その商品でしか手に入らないので、まとめのサムネからだけ選ばせる
		internal static bool IsGroupOnly(NailDesign design)
		{
			foreach (NailDesignGroup group in Load().Values)
			{
				if (string.IsNullOrEmpty(group.Url) || design.Url != group.Url) continue;
				if (group.Members.Contains(design.DesignName)) return true;
			}
			return false;
		}

		// 着用数はネイルの名前で数えているので、まとめは収録ネイルの数を足して使う
		internal static int UseCountOf(NailDesign entry, IReadOnlyDictionary<string, int> useCounts)
		{
			NailDesignGroup? group = Find(entry.DesignName);
			if (group == null) return useCounts.GetValueOrDefault(entry.DesignName, 0);
			return group.Members.Sum(member => useCounts.GetValueOrDefault(member, 0));
		}

		/// <summary>キャッシュをクリアする(JSON変更後に呼ぶ)</summary>
		internal static void ClearCache()
		{
			_cached = null;
		}
	}
}
