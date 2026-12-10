#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace world.anlabo.mdnailtool.Editor
{
	[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
	public static class MDNailToolDefines
	{
		// [An-Labo.Virtual] フォルダはユーザーが Assets 配下の任意位置に配置可能.
		// AssetDatabase で動的探索し、見つかった先頭を採用.
		private const string AN_LABO_VIRTUAL_FOLDER_NAME = "[An-Labo.Virtual]";
		private const string AN_LABO_VIRTUAL_DEFAULT_PATH = "Assets/" + AN_LABO_VIRTUAL_FOLDER_NAME;

		private static string? _anLaboVirtualRootCache;

		public static string AN_LABO_VIRTUAL_ROOT_PATH {
			get {
				if (_anLaboVirtualRootCache != null) return _anLaboVirtualRootCache;
				// 想定場所 (Assets 直下) を先見て、あればそのまま使う. 9割のユーザーがここで終わる.
				if (AssetDatabase.IsValidFolder(AN_LABO_VIRTUAL_DEFAULT_PATH)) {
					_anLaboVirtualRootCache = AN_LABO_VIRTUAL_DEFAULT_PATH;
					return _anLaboVirtualRootCache;
				}
				// 想定場所に無い場合のみ全 Assets を走査.
				string[] guids = AssetDatabase.FindAssets(AN_LABO_VIRTUAL_FOLDER_NAME);
				List<string> matches = guids
					.Select(AssetDatabase.GUIDToAssetPath)
					.Where(p => !string.IsNullOrEmpty(p) && Path.GetFileName(p) == AN_LABO_VIRTUAL_FOLDER_NAME && AssetDatabase.IsValidFolder(p))
					.Distinct()
					.ToList();
				if (matches.Count == 0) {
					_anLaboVirtualRootCache = AN_LABO_VIRTUAL_DEFAULT_PATH;
				} else {
					if (matches.Count > 1) {
						Debug.LogError($"[NailTool] {AN_LABO_VIRTUAL_FOLDER_NAME} フォルダが複数見つかりました: {string.Join(", ", matches)} . 先頭を採用: {matches[0]}");
					}
					_anLaboVirtualRootCache = matches[0];
				}
				return _anLaboVirtualRootCache;
			}
		}

		// テスト/ユーザーがフォルダ移動した直後に強制再探索したい時に呼ぶ.
		public static void InvalidateAnLaboVirtualRootCache() {
			_anLaboVirtualRootCache = null;
		}

		public static string ROOT_ASSET_PATH => AN_LABO_VIRTUAL_ROOT_PATH + "/An-Labo Nail Tool/";

		// ---- Nail Chip v2 update badge ----
		// MDollnailのBOOTH商品ページURL (v2更新誘導用、空文字ならスキップ)
		public const string MDOLL_NAIL_BOOTH_URL = "https://minuetdoll.booth.pm/items/3114352";
		// ⑨未購入案内用: ネイルラボ (コレクションサイト)
		public const string ANLABO_NAILLAB_URL = "https://anlabo.world/nail-lab/";
		public static string GENERATED_ASSET_PATH => ROOT_ASSET_PATH + "Generated/";
		public static string CUSTOM_NAIL_ROOT_PATH => ROOT_ASSET_PATH + "CustomNails/";
		public static string CUSTOM_NAIL_TEXTURE_PATH => CUSTOM_NAIL_ROOT_PATH + "Texture/";
		public static string CUSTOM_NAIL_GENERATED_PATH => CUSTOM_NAIL_ROOT_PATH + "Shader/";
		public static string BACKUP_PATH => ROOT_ASSET_PATH + "Backup/";
		public static string REPORT_PATH => ROOT_ASSET_PATH + "Report/";

		public const string ROOT_PACKAGE_PATH = "Packages/world.anlabo.mdnailtool/";
		
		private const string PACKAGE_RESOURCE_PATH = ROOT_PACKAGE_PATH + "Resource/";

		// Stage8: 静的リソースは Package 配下を直接読む. Assets/Resource/ への zip 展開キャッシュは廃止.
		public const string RESOURCE_PATH = PACKAGE_RESOURCE_PATH;

		public static void ClearResourcePathCache() {
			// Stage8: RESOURCE_PATH 固定化により no-op. 旧コード互換のため残置.
		}
		public static string LANG_FILE_PATH => RESOURCE_PATH + "Lang/langs.json";
		public static string DB_PATH => RESOURCE_PATH + "DB/";
		public static string DB_SHOP_FILE_PATH => DB_PATH + "shop.json";
		public static string DB_NAIL_SHAPE_FILE_PATH => DB_PATH + "nailShape.json";
		public static string DB_NAIL_DESIGN_FILE_PATH => DB_PATH + "nailDesign.json";
		public static string DB_NAIL_DESIGN_GROUP_FILE_PATH => DB_PATH + "nailDesignGroup.json";
		public static string DB_ADDITIONAL_ASSETS_FILE_PATH => DB_PATH + "additionalAssets.json";
		public static string DB_CHANGELOG_FILE_PATH => DB_PATH + "changelog.json";
		public static string DB_FAQ_FILE_PATH => DB_PATH + "faq.json";
		public static string NAIL_DESIGN_PATH => RESOURCE_PATH + "Nail/Design/";

		public static string SHADER_PRESET_BUILTIN_PATH => RESOURCE_PATH + "Nail/ShaderPresets/";
		public static string SHADER_PRESET_USER_PATH => ROOT_ASSET_PATH + "ShaderPresets/";

		public static string LEGACY_DESIGN_PATH => AN_LABO_VIRTUAL_ROOT_PATH + "/【Nail】/";
		public const string PREVIEW_SHADER_GUID = MDNailToolGuids.PreviewShader;
		public const string PREVIEW_PREFAB_GUID = MDNailToolGuids.PreviewPrefab;
		public const string GRAY_SHADER_GUID = MDNailToolGuids.GrayShader;

		public const string LEFT_THUMB_DISTAL = "Left Thumb Distal";
		public const string LEFT_INDEX_DISTAL = "Left Index Distal";
		public const string LEFT_MIDDLE_DISTAL = "Left Middle Distal";
		public const string LEFT_RING_DISTAL = "Left Ring Distal";
		public const string LEFT_LITTLE_DISTAL = "Left Little Distal";


		public const string RIGHT_THUMB_DISTAL = "Right Thumb Distal";
		public const string RIGHT_INDEX_DISTAL = "Right Index Distal";
		public const string RIGHT_MIDDLE_DISTAL = "Right Middle Distal";
		public const string RIGHT_RING_DISTAL = "Right Ring Distal";
		public const string RIGHT_LITTLE_DISTAL = "Right Little Distal";

		public const string LEFT_FOOT = "LeftFoot";
		public const string LEFT_TOES = "LeftToes";
		public const string RIGHT_FOOT = "RightFoot";
		public const string RIGHT_TOES = "RightToes";

		public const string LEFT_FOOT_THUMB = "Left Foot Thumb";
		public const string LEFT_FOOT_INDEX = "Left Foot Index";
		public const string LEFT_FOOT_MIDDLE = "Left Foot Middle";
		public const string LEFT_FOOT_RING = "Left Foot Ring";
		public const string LEFT_FOOT_LITTLE = "Left Foot Little";

		public const string RIGHT_FOOT_THUMB = "Right Foot Thumb";
		public const string RIGHT_FOOT_INDEX = "Right Foot Index";
		public const string RIGHT_FOOT_MIDDLE = "Right Foot Middle";
		public const string RIGHT_FOOT_RING = "Right Foot Ring";
		public const string RIGHT_FOOT_LITTLE = "Right Foot Little";

		public const string HAND_L_THUMB = "HandL.Thumb";
		public const string HAND_L_INDEX = "HandL.Index";
		public const string HAND_L_MIDDLE = "HandL.Middle";
		public const string HAND_L_RING = "HandL.Ring";
		public const string HAND_L_LITTLE = "HandL.Little";

		public const string HAND_R_THUMB = "HandR.Thumb";
		public const string HAND_R_INDEX = "HandR.Index";
		public const string HAND_R_MIDDLE = "HandR.Middle";
		public const string HAND_R_RING = "HandR.Ring";
		public const string HAND_R_LITTLE = "HandR.Little";

		public const string FOOT_L_THUMB = "FootL.Thumb";
		public const string FOOT_L_INDEX = "FootL.Index";
		public const string FOOT_L_MIDDLE = "FootL.Middle";
		public const string FOOT_L_RING = "FootL.Ring";
		public const string FOOT_L_LITTLE = "FootL.Little";

		public const string FOOT_R_THUMB = "FootR.Thumb";
		public const string FOOT_R_INDEX = "FootR.Index";
		public const string FOOT_R_MIDDLE = "FootR.Middle";
		public const string FOOT_R_RING = "FootR.Ring";
		public const string FOOT_R_LITTLE = "FootR.Little";


		public enum TargetFingerAndToe
		{
			All = -1,
			LeftThumb = 0,
			LeftIndex = 1,
			LeftMiddle = 2,
			LeftRing = 3,
			LeftLittle = 4,
			RightThumb = 5,
			RightIndex = 6,
			RightMiddle = 7,
			RightRing = 8,
			RightLittle = 9,
			LeftToes = 10,
			RightToes = 11,
			LeftFootThumb = 12,
			LeftFootIndex = 13,
			LeftFootMiddle = 14,
			LeftFootRing = 15,
			LeftFootLittle = 16,
			RightFootThumb = 17,
			RightFootIndex = 18,
			RightFootMiddle = 19,
			RightFootRing = 20,
			RightFootLittle = 21,
		}

		public enum TargetFinger
		{
			All = -1,
			LeftThumb = 0,
			LeftIndex = 1,
			LeftMiddle = 2,
			LeftRing = 3,
			LeftLittle = 4,
			RightThumb = 5,
			RightIndex = 6,
			RightMiddle = 7,
			RightRing = 8,
			RightLittle = 9
		}

		public static readonly IReadOnlyList<HumanBodyBones> HANDS_HUMAN_BODY_BONE_LIST = Array.AsReadOnly(new[] {
			HumanBodyBones.LeftThumbDistal,
			HumanBodyBones.LeftIndexDistal,
			HumanBodyBones.LeftMiddleDistal,
			HumanBodyBones.LeftRingDistal,
			HumanBodyBones.LeftLittleDistal,
			HumanBodyBones.RightThumbDistal,
			HumanBodyBones.RightIndexDistal,
			HumanBodyBones.RightMiddleDistal,
			HumanBodyBones.RightRingDistal,
			HumanBodyBones.RightLittleDistal,
		});

		public const HumanBodyBones LEFT_TOE_HUMAN_BODY_BONE = HumanBodyBones.LeftToes;
		public const HumanBodyBones RIGHT_TOE_HUMAN_BODY_BONE = HumanBodyBones.RightToes;

		public static readonly IReadOnlyList<string> TARGET_BONE_NAME_LIST = Array.AsReadOnly(new[] {
			LEFT_THUMB_DISTAL,
			LEFT_INDEX_DISTAL,
			LEFT_MIDDLE_DISTAL,
			LEFT_RING_DISTAL,
			LEFT_LITTLE_DISTAL,
			RIGHT_THUMB_DISTAL,
			RIGHT_INDEX_DISTAL,
			RIGHT_MIDDLE_DISTAL,
			RIGHT_RING_DISTAL,
			RIGHT_LITTLE_DISTAL,
			LEFT_TOES,
			RIGHT_TOES,
			LEFT_FOOT_THUMB,
			LEFT_FOOT_INDEX,
			LEFT_FOOT_MIDDLE,
			LEFT_FOOT_RING,
			LEFT_FOOT_LITTLE,
			RIGHT_FOOT_THUMB,
			RIGHT_FOOT_INDEX,
			RIGHT_FOOT_MIDDLE,
			RIGHT_FOOT_RING,
			RIGHT_FOOT_LITTLE
		});

		public static readonly IReadOnlyList<string> TARGET_HANDS_BONE_NAME_LIST = Array.AsReadOnly(new[] {
			LEFT_THUMB_DISTAL,
			LEFT_INDEX_DISTAL,
			LEFT_MIDDLE_DISTAL,
			LEFT_RING_DISTAL,
			LEFT_LITTLE_DISTAL,
			RIGHT_THUMB_DISTAL,
			RIGHT_INDEX_DISTAL,
			RIGHT_MIDDLE_DISTAL,
			RIGHT_RING_DISTAL,
			RIGHT_LITTLE_DISTAL
		});

		public static readonly IReadOnlyList<string> LEFT_FOOT_FINGER_BONE_NAME_LIST = Array.AsReadOnly(new[] {
			LEFT_FOOT_THUMB,
			LEFT_FOOT_INDEX,
			LEFT_FOOT_MIDDLE,
			LEFT_FOOT_RING,
			LEFT_FOOT_LITTLE,
			LEFT_TOES
		});

		public static readonly IReadOnlyList<string> RIGHT_FOOT_FINGER_BONE_NAME_LIST = Array.AsReadOnly(new[] {
			RIGHT_FOOT_THUMB,
			RIGHT_FOOT_INDEX,
			RIGHT_FOOT_MIDDLE,
			RIGHT_FOOT_RING,
			RIGHT_FOOT_LITTLE,
			RIGHT_TOES
		});

		public static readonly IReadOnlyList<string> HANDS_NAIL_OBJECT_NAME_LIST = Array.AsReadOnly(new[] {
			HAND_L_THUMB ,
			HAND_L_INDEX,
			HAND_L_MIDDLE,
			HAND_L_RING ,
			HAND_L_LITTLE,
			HAND_R_THUMB,
			HAND_R_INDEX,
			HAND_R_MIDDLE,
			HAND_R_RING,
			HAND_R_LITTLE
		});

		public static readonly IReadOnlyList<string> LEFT_FOOT_NAIL_OBJECT_NAME_LIST = Array.AsReadOnly(new[] {
			FOOT_L_THUMB,
			FOOT_L_INDEX,
			FOOT_L_MIDDLE,
			FOOT_L_RING,
			FOOT_L_LITTLE
		});

		public static readonly IReadOnlyList<string> RIGHT_FOOT_NAIL_OBJECT_NAME_LIST = Array.AsReadOnly(new[] {
			FOOT_R_THUMB,
			FOOT_R_INDEX,
			FOOT_R_MIDDLE,
			FOOT_R_RING,
			FOOT_R_LITTLE
		});


		private const string PACKAGE_JSON_GUID = "ebc756db0be878d4a9e25917bfb98ab4";
		public static string Version
		{
			get
			{
				string packagePath = AssetDatabase.GUIDToAssetPath(PACKAGE_JSON_GUID);
				if (string.IsNullOrEmpty(packagePath))
				{
					packagePath = ROOT_PACKAGE_PATH + "package.json";
				}
				TextAsset packageAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(packagePath);
				if (packageAsset == null) return "0.0.0";
				JObject package = JObject.Parse(packageAsset.text);
				return package.GetValue("version")?.Value<string>() ?? "0.0.0";
			}
		}



	}
}
