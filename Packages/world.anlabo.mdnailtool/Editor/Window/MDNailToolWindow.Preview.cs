#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using VRC.SDK3.Avatars.Components;
using world.anlabo.mdnailtool.Editor.Core;
using world.anlabo.mdnailtool.Editor.Entity;
using world.anlabo.mdnailtool.Editor.Model;
using world.anlabo.mdnailtool.Editor.NailDesigns;
using world.anlabo.mdnailtool.Editor.VisualElements;
using static world.anlabo.mdnailtool.Editor.Language.LanguageManager;
using Avatar = world.anlabo.mdnailtool.Editor.Entity.Avatar;
using Object = UnityEngine.Object;
using Newtonsoft.Json;
using world.anlabo.mdnailtool.Editor;
using world.anlabo.mdnailtool.Editor.Window.Domain;
using world.anlabo.mdnailtool.Editor.Window.Controllers;

namespace world.anlabo.mdnailtool.Editor.Window
{
	public partial class MDNailToolWindow
	{
		// まとめのサムネから開いている間だけ入る。バリアントの欄にまとめの収録ネイルを並べるために使う
		private string? _activeDesignGroup;

		private void OnSelectNail(string designName)
		{
			NailDesignGroup? group = DBNailDesignGroup.Find(designName);
			this._activeDesignGroup = group?.GroupName;
			if (this.TryAddMultiNail(designName)) return;
			if (group != null)
			{
				using DBNailDesign dbNailDesign = new();
				NailDesign? first = DBNailDesignGroup.FindInstalledMembers(dbNailDesign, group).FirstOrDefault();
				if (first == null) return;
				designName = first.DesignName;
			}
			this.ShowNailDesign(designName, null, null);
		}

		// 素材・色を指定した時はその組み合わせを表示する。未指定・未導入なら先頭を使う。
		private void ShowNailDesign(string designName, string? preferredMaterial, string? preferredColor)
		{
			if (this._enableDirectMaterial != null) this._enableDirectMaterial.value = false;
			using DBNailDesign dbNailDesign = new();
			NailDesign? design = dbNailDesign.FindNailDesignByDesignName(designName);
			if (design?.DesignName == null) return;
			if (!INailProcessor.IsInstalledDesign(design.DesignName))
			{
				design = dbNailDesign.FindChildVariants(design.DesignName)
					.FirstOrDefault(child => INailProcessor.IsInstalledDesign(child.DesignName));
				if (design?.DesignName == null) return;
				designName = design.DesignName;
			}
			ResourceAutoExtractor.EnsureDesignExtracted(designName);
			INailProcessor nailProcessor = INailProcessor.CreateNailDesign(design.DesignName);

			List<string> materialPopupElements = design.MaterialVariation != null ?
				design.MaterialVariation.Where(pair => nailProcessor.IsInstalledMaterialVariation(pair.Value.MaterialName)).Select(pair => pair.Value.MaterialName).ToList() : new List<string> { "" };
			string materialValue = preferredMaterial != null && materialPopupElements.Contains(preferredMaterial)
				? preferredMaterial : materialPopupElements.FirstOrDefault() ?? "";

			List<string> colorPopupElements = design.ColorVariation
				.Where(pair => nailProcessor.IsInstalledColorVariation(materialValue, pair.Value.ColorName)).Select(pair => pair.Value.ColorName).ToList();
			string colorValue = preferredColor != null && colorPopupElements.Contains(preferredColor)
				? preferredColor : colorPopupElements.FirstOrDefault() ?? "";

			foreach (NailDesignDropDowns nailDesignDropDowns in this._nailDesignDropDowns!)
			{
				nailDesignDropDowns.SetValue(designName, materialValue, materialPopupElements, colorValue, colorPopupElements);
			}

			this._nailMaterialDropDown!.choices = materialPopupElements;
			this._nailMaterialDropDown!.SetValueWithoutNotify(materialValue);
			this._nailColorDropDown!.choices = colorPopupElements;
			this._nailColorDropDown!.SetValueWithoutNotify(colorValue);

			// 追加マテリアル・追加オブジェクトのデフォルトをプレビュー前に設定
			this.UpdateAdditionalMaterialSourceDefault();
			this.UpdateAdditionalObjectSourceDefault();

			this.UpdateNailShapeFilter(nailProcessor);
			this.UpdatePreview();
			this.RequestScenePreviewUpdate();

			// バリアントドロップダウンを更新（マテリアルバリエーション欄と入れ替え表示）
			// まとめのサムネから来た時は、まとめの収録ネイルのうち持っている物を並べる
			NailDesignGroup? activeGroup = DBNailDesignGroup.Find(this._activeDesignGroup);
			List<NailDesign> groupMembers = activeGroup != null
				? DBNailDesignGroup.FindInstalledMembers(dbNailDesign, activeGroup)
				: new List<NailDesign>();
			if (!groupMembers.Any(member => member.DesignName == designName)) this._activeDesignGroup = null;

			string? parentName = design.ParentVariant;
			string parentDesignName = !string.IsNullOrEmpty(parentName) ? parentName! : designName;
			IReadOnlyList<NailDesign> variantChildren = dbNailDesign.FindChildVariants(parentDesignName);
			if (this._activeDesignGroup != null && this._nailVariantDropDown != null)
			{
				string langKey = CurrentLanguageData.language;
				this._variantDisplayNames = new Dictionary<string, string>();
				var variantChoices = new List<string>();
				foreach (NailDesign member in groupMembers)
				{
					this._variantDisplayNames[member.DesignName] = member.DisplayNames?.GetValueOrDefault(langKey, member.DesignName) ?? member.DesignName;
					variantChoices.Add(member.DesignName);
				}
				this.ShowVariantDropDown(variantChoices, designName);
			}
			else if (variantChildren.Count > 0 && this._nailVariantDropDown != null)
			{
				string langKey = CurrentLanguageData.language;
				this._variantDisplayNames = new Dictionary<string, string>();
				var variantChoices = new List<string>();

				// 親
				NailDesign? parentDesign = dbNailDesign.FindNailDesignByDesignName(parentDesignName);
				if (parentDesign != null && INailProcessor.IsInstalledDesign(parentDesign.DesignName))
				{
					string pDisplay = parentDesign.DisplayNames?.GetValueOrDefault(langKey, parentDesign.DesignName) ?? parentDesign.DesignName;
					this._variantDisplayNames[parentDesignName] = pDisplay;
					variantChoices.Add(parentDesignName);
				}

				// 子
				foreach (NailDesign child in variantChildren)
				{
					if (!INailProcessor.IsInstalledDesign(child.DesignName)) continue;
					string cDisplay = child.DisplayNames?.GetValueOrDefault(langKey, child.DesignName) ?? child.DesignName;
					this._variantDisplayNames[child.DesignName] = cDisplay;
					variantChoices.Add(child.DesignName);
				}

				this.ShowVariantDropDown(variantChoices, designName);
			}
			else
			{
				// バリアントなし → マテリアルドロップダウンを表示、バリアントを隠す
				this._nailMaterialDropDown!.style.display = DisplayStyle.Flex;
				if (this._nailVariantDropDown != null)
				{
					this._nailVariantDropDown.style.display = DisplayStyle.None;
				}
			}
			this.UpdateStepSectionStates();
		}

		private void ShowVariantDropDown(List<string> variantChoices, string designName)
		{
			if (this._nailVariantDropDown == null || this._variantDisplayNames == null) return;
			var displayMap = this._variantDisplayNames;
			this._nailVariantDropDown.choices = variantChoices;
			this._nailVariantDropDown.SetValueWithoutNotify(designName);
			this._nailVariantDropDown.formatListItemCallback = name =>
				name != null && displayMap.TryGetValue(name, out string? dn) ? dn : name ?? "";
			this._nailVariantDropDown.formatSelectedValueCallback = name =>
				name != null && displayMap.TryGetValue(name, out string? dn) ? dn : name ?? "";

			// マテリアルドロップダウンを隠し、バリアントドロップダウンを表示
			this._nailMaterialDropDown!.style.display = DisplayStyle.None;
			this._nailVariantDropDown.style.display = DisplayStyle.Flex;
		}

		private void OnChangeNailVariantDropDown(ChangeEvent<string> evt)
		{
			if (string.IsNullOrEmpty(evt.newValue)) return;
			this.ShowNailDesign(evt.newValue, null, null);
		}

		private void OnChangeEnableDirectMaterial(ChangeEvent<bool> evt)
		{
			GlobalSetting.DirectMaterialEnabled = evt.newValue;
			if (this._directMaterialFieldRow != null)
			{
				this._directMaterialFieldRow.style.display = evt.newValue ? DisplayStyle.Flex : DisplayStyle.None;
			}
			if (this._customNailTextureRow != null)
				this._customNailTextureRow.style.display = evt.newValue && GlobalSetting.EnableBetaFeatures ? DisplayStyle.Flex : DisplayStyle.None;
			this.UpdateNailShapeFilter();
			this.UpdatePreview();
			this.RequestScenePreviewUpdate();
			this.UpdateStepSectionStates();
		}

		private void OnSelectExternalNail()
		{
			// 外部マテリアルはまとめて登録の対象外。
			if (this.IsMultiNailMode) return;
			if (this._enableDirectMaterial != null) this._enableDirectMaterial.value = true;
			this.RebuildCustomNailTextures();
		}

		private bool _settingCustomNailMaterial;

		private void RebuildCustomNailTextures()
		{
			if (!GlobalSetting.EnableBetaFeatures || this._customNailTextureSelect == null) return;
			this._customNailTexturePaths.Clear();
			this._customNailTexturePaths.AddRange(CustomNailTextureService.FindTexturePaths());
			// Include subfolder and extension in labels; selection uses the index, not a name lookup.
			List<string> names = this._customNailTexturePaths.Select(path => path.Substring(MDNailToolDefines.CUSTOM_NAIL_TEXTURE_PATH.Length)).ToList();
			string prompt = S("window.custom_nail_texture_prompt") ?? "Select a texture";
			List<string> choices = new() { prompt };
			choices.AddRange(names);
			this._customNailTextureSelect.choices = choices;
			string savedPath = GlobalSetting.CustomNailTexturePath;
			var source = GlobalSetting.DirectMaterialSource;
			int savedIndex = source == GlobalSetting.MaterialSelectionSource.CustomTexture
				? this._customNailTexturePaths.IndexOf(savedPath) : -1;
			if (source == GlobalSetting.MaterialSelectionSource.None && this._customNailTexturePaths.Count == 1) savedIndex = 0;
			this._customNailTextureSelect.SetValueWithoutNotify(savedIndex >= 0 ? names[savedIndex] : prompt);
			if (source == GlobalSetting.MaterialSelectionSource.Manual) return;
			if (savedIndex < 0 && source == GlobalSetting.MaterialSelectionSource.CustomTexture)
			{
				SetCustomNailTextureFailure();
				return;
			}
			if (savedIndex >= 0 && this._materialObjectField?.value == null)
				this.ApplyCustomNailTexture(savedIndex);
		}

		private void OnChangeCustomNailTexture(ChangeEvent<string> evt)
		{
			if (this._customNailTextureSelect == null || string.IsNullOrEmpty(evt.newValue)) return;
			int index = this._customNailTextureSelect.index - 1;
			if (index < 0 || index >= this._customNailTexturePaths.Count)
			{
				GlobalSetting.CustomNailTexturePath = "";
				GlobalSetting.DirectMaterialSource = GlobalSetting.MaterialSelectionSource.None;
				SetCustomNailTextureFailure();
				return;
			}
			this.ApplyCustomNailTexture(index);
		}

		private void ApplyCustomNailTexture(int index)
		{
			if (!GlobalSetting.EnableBetaFeatures) return;
			if (index < 0 || index >= this._customNailTexturePaths.Count) return;
			string texturePath = this._customNailTexturePaths[index];
			GlobalSetting.DirectMaterialSource = GlobalSetting.MaterialSelectionSource.CustomTexture;
			// Keep the attempted choice on failure; never silently restore a previously successful image.
			GlobalSetting.CustomNailTexturePath = texturePath;
			Material? material;
			try { material = CustomNailTextureService.BuildMaterial(texturePath); }
			catch (Exception) { SetCustomNailTextureFailure(); return; }
			if (material == null) { SetCustomNailTextureFailure(); return; }
			if (this._customNailTextureError != null) this._customNailTextureError.style.display = DisplayStyle.None;
			GlobalSetting.CustomNailTexturePath = texturePath;
			if (this._materialObjectField == null) return;
			this.SetCustomNailMaterialField(material);
		}

		private void SetCustomNailMaterialField(Material? material)
		{
			if (this._materialObjectField == null) return;
			this._settingCustomNailMaterial = true;
			try
			{
				if (this._nailDesignDropDowns == null) this._materialObjectField.SetValueWithoutNotify(material);
				else this._materialObjectField.value = material;
			}
			finally { this._settingCustomNailMaterial = false; }
		}

		private void SetCustomNailTextureFailure()
		{
			if (this._customNailTextureError != null)
			{
				this._customNailTextureError.text = S("error.custom_nail.material_failed") ?? "Custom nail material could not be prepared.";
				this._customNailTextureError.style.display = DisplayStyle.Flex;
			}
			this.SetCustomNailMaterialField(null);
		}

		private Material? GetDirectMaterial()
		{
			if (this._enableDirectMaterial != null && !this._enableDirectMaterial.value) return null;
			// まとめて登録は各デザインのマテリアルで付けるので、プレビューも直接指定を使わない。
			if (this.IsMultiNailMode) return null;
			return this._materialObjectField?.value as Material;
		}

		private void OnChangeMaterial(ChangeEvent<Object?> evt)
		{
			if (!this._settingCustomNailMaterial)
			{
				GlobalSetting.DirectMaterialSource = GlobalSetting.MaterialSelectionSource.Manual;
				GlobalSetting.CustomNailTexturePath = "";
				if (this._customNailTextureSelect != null)
					this._customNailTextureSelect.SetValueWithoutNotify(S("window.custom_nail_texture_prompt") ?? "Select a texture");
				if (this._customNailTextureError != null) this._customNailTextureError.style.display = DisplayStyle.None;
			}
			this.UpdateNailShapeFilter(); this.UpdatePreview(); this.RequestScenePreviewUpdate(); this.UpdateStepSectionStates();
		}
		private void OnChangeShapeDropDown(ChangeEvent<string> evt) { GlobalSetting.LastUseShapeName = evt.newValue; this.UpdatePreview(); this.RequestScenePreviewUpdate(); this.UpdateStepSectionStates(); }
		private void OnChangeNailMaterialDropDown(ChangeEvent<string?> evt)
		{
			if (evt.newValue == null) return;
			foreach (var dd in this._nailDesignDropDowns!) dd.SetMaterialValue(evt.newValue);
			this.UpdatePreview();
			this.RequestScenePreviewUpdate();
			this.UpdateStepSectionStates();
		}
		private void OnChangeNailColorDropDown(ChangeEvent<string?> evt)
		{
			if (evt.newValue == null) return;
			foreach (var dd in this._nailDesignDropDowns!) dd.SetColorValue(evt.newValue);
			this.UpdatePreview();
			this.RequestScenePreviewUpdate();
			this.UpdateStepSectionStates();
		}
		private void OnChangeNailDesign(ChangeEvent<string?> evt)
		{
			if (evt.target is DropdownField { name: "NailDesignDropDowns-DesignDropDown" }) this.UpdateNailShapeFilter();
			this.UpdatePreview();
			this.RequestScenePreviewUpdate();
		}

		private void OpenSelectedNailInBrowser()
		{
			string? designName = this.GetPrimarySelectedDesignName();
			string url = string.IsNullOrEmpty(designName)
				? (S("link.catalog") ?? MDNailToolDefines.ANLABO_NAILLAB_URL)
				: BuildNailLabUrl(designName!);
			Application.OpenURL(url);
		}

		private string? GetPrimarySelectedDesignName()
		{
			if (this._nailDesignDropDowns == null) return null;
			foreach (NailDesignDropDowns dropdowns in this._nailDesignDropDowns)
			{
				string designName = dropdowns.GetSelectedDesignName();
				if (!string.IsNullOrEmpty(designName)) return designName;
			}
			return null;
		}

		private static string BuildNailLabUrl(string designName)
		{
			string slug = BuildNailLabSlug(designName);
			if (string.IsNullOrEmpty(slug)) return MDNailToolDefines.ANLABO_NAILLAB_URL;
			return $"https://anlabo.world/nail-lab/{slug}/";
		}

		private static string BuildNailLabSlug(string designName)
		{
			StringBuilder sb = new();
			foreach (char c in designName)
			{
				if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
				else if ((c == ' ' || c == '-' || c == '_') && sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
			}
			return sb.ToString().Trim('-');
		}

		private void UpdateNailShapeFilter(INailProcessor? processor = null)
		{
			if (this.GetDirectMaterial() != null) { this._nailShapeDropDown!.SetFilter(_ => true); return; }
			if (processor != null) { this._nailShapeDropDown!.SetFilter(processor.IsSupportedNailShape); return; }

			HashSet<string> designNameSet = this._nailDesignDropDowns!
				.Select(downs => downs.GetSelectedDesignName())
				.Where(n => !string.IsNullOrEmpty(n))
				.ToHashSet();
			using DBNailDesign dbNailDesign = new();
			List<INailProcessor> processors = designNameSet.Select(INailProcessor.CreateNailDesign).ToList();
			if (processors.Count == 0) { this._nailShapeDropDown!.SetFilter(_ => true); return; }
			this._nailShapeDropDown!.SetFilter(shapeName => processors.All(p => p.IsSupportedNailShape(shapeName)));
		}

		private void UpdatePreview()
		{
			string nailShapeName = this._nailShapeDropDown?.value ?? GlobalSetting.LastUseShapeName ?? "oval";
			if (string.IsNullOrEmpty(nailShapeName)) nailShapeName = "oval";
			if (string.IsNullOrEmpty(nailShapeName)) return;

			Mesh?[]? overrideMeshes = this._nailShapeDropDown?.GetSelectedShapeMeshes();
			if (overrideMeshes == null) return;

			this._nailPreviewController?.ChangeNailShape(overrideMeshes);
			this._nailPreviewController?.ChangeFootNailMesh(nailShapeName);

			bool isHandActive = this._tglHandActive?.value ?? true;
			bool isFootActive = this._tglFootActive?.value ?? false;
			this._nailPreviewController?.UpdateVisibility(isHandActive, isFootActive);

			(INailProcessor, string, string)[] designAndVariationNames = this.GetNailProcessors();

			Material? directMaterial = this.GetDirectMaterial();

			var perFingerAddMats = this.BuildPerFingerAdditionalMaterials(true);
			var perFingerAddObjs = this.BuildPerFingerAdditionalObjects(true);

			this._nailPreviewController?.ChangeNailMaterial(designAndVariationNames, nailShapeName, directMaterial,
				true, perFingerAddMats);
			this._nailPreviewController?.ChangeAdditionalObjects(designAndVariationNames, nailShapeName, perFingerAddObjs);
		}

		private void RequestScenePreviewUpdate()
		{
			if (!GlobalSetting.EnableSceneWearingPreview) return;

			this._scenePreviewSchedule?.Pause();
			this._scenePreviewSchedule = this.rootVisualElement.schedule
				.Execute(() => this.UpdateScenePreview(immediate: true))
				.StartingIn(SCENE_PREVIEW_DEBOUNCE_MS);
		}

		private void UpdateScenePreview(bool immediate)
		{
			if (!GlobalSetting.EnableSceneWearingPreview) return;

			var avatar = this._avatarObjectField?.value as VRCAvatarDescriptor;
			if (avatar == null) return;

			using var temporaryPrefabs = world.anlabo.mdnailtool.Editor.NailDesigns.NailPrefabBuilder.BeginTemporaryScope();
			GameObject? originalPrefab = this._avatarDropDowns?.GetSelectedPrefab();
			if (originalPrefab == null) return;
			var prefab = originalPrefab;

			string nailShapeName = this._nailShapeDropDown?.value ?? GlobalSetting.LastUseShapeName ?? "oval";
			if (string.IsNullOrEmpty(nailShapeName)) nailShapeName = "oval";
			if (string.IsNullOrEmpty(nailShapeName)) return;

			var avatarVariationForShape = this._avatarDropDowns?.GetSelectedAvatarVariation();
			NailPrefabNodeData[]? shapeNailNodes = avatarVariationForShape?.NailNodes;

			// BakeBS OFF: バリアント選択時はプレハブを丸ごと差し替え
			bool bakeBS = this._bakeBlendShapes?.value == true && this._forModularAvatar?.value == true;
			if (!bakeBS)
			{
				var bsPopup = this._avatarDropDowns?.BlendShapeVariantPopup;
				if (bsPopup != null && bsPopup.index > 0)
				{
					GameObject? variantPrefab = this.ResolveVariantPrefabForPreview(bsPopup.value, out NailPrefabNodeData[]? variantNailNodes);
					if (variantPrefab != null)
					{
						prefab = variantPrefab;
						if (variantNailNodes != null && variantNailNodes.Length > 0) shapeNailNodes = variantNailNodes;
					}
				}
			}

			// シェイプ別 Prefab ([Oval]〜.prefab 等) を解決して着用と同じPrefabでプレビュー.
			// disk fallback 失敗時 (NailNodes 経路) は、そのprefabの生成元NailNodesを渡す.
			prefab = NailSetupProcessor.ResolveShapePrefab(prefab, nailShapeName, shapeNailNodes);

			Mesh?[]? overrideMeshes = this._nailShapeDropDown?.GetSelectedShapeMeshes();
			if (overrideMeshes == null) overrideMeshes = new Mesh?[0];

			bool isHandActive = this._tglHandActive?.value ?? true;
			bool isFootActive = this._tglFootActive?.value ?? false;

			(INailProcessor, string, string)[] designAndVariationNames = this.GetNailProcessors();
			Material? directMaterial = this.GetDirectMaterial();

			var perFingerAddMats = this.BuildPerFingerAdditionalMaterials(true);
			var perFingerAddObjs = this.BuildPerFingerAdditionalObjects(true);

			bool armatureCompensation = this._armatureScaleCompensation?.value == true;

			this._scenePreviewController ??= new MDNailScenePreviewController(SCENE_PREVIEW_NAME);
			this._scenePreviewController.Update(
				avatar,
				prefab,
				overrideMeshes,
				nailShapeName,
				isHandActive,
				isFootActive,
				designAndVariationNames,
				directMaterial,
				true,
				perFingerAddMats,
				perFingerAddObjs,
				armatureCompensation
			);

			// BakeBS ON: 体のBlendShape値に基づいてネイル位置を補間
			if (bakeBS)
			{
				this.ApplyVariantPositionBlend(avatar, prefab, nailShapeName);
			}


		}


		private void CleanupScenePreview()
		{
			VRCAvatarDescriptor? avatar = this._avatarObjectField?.value as VRCAvatarDescriptor;
			// Restore the recorded state before discarding the controller, including disabled originals.
			this._scenePreviewController?.ForceRestoreAllRenderers();
			this._scenePreviewController?.Cleanup(avatar);
			this._scenePreviewController = null;

		}

		/// <summary>
		/// BlendShapeバリアント名からバリアントプレハブを解決する（着用プレビュー用）。
		/// 選択中のネイルシェイプに対応するプレハブまで解決して返す。
		/// </summary>
		private GameObject? ResolveVariantPrefabForPreview(string variantName, out NailPrefabNodeData[]? variantNailNodes)
		{
			variantNailNodes = null;
			AvatarBlendShapeVariant[]? variants = this.GetBlendShapeVariants();
			if (variants == null) return null;

			AvatarBlendShapeVariant? variant = variants.FirstOrDefault(v => v.Name == variantName);
			if (variant == null) return null;

			if (variant.NailNodes != null && variant.NailNodes.Length > 0)
			{
				variantNailNodes = variant.NailNodes;
				return world.anlabo.mdnailtool.Editor.NailDesigns.NailPrefabBuilder.BuildTemporaryFromNodes(variant.NailNodes, variant.Name ?? "variant");
			}

			if (string.IsNullOrEmpty(variant.NailPrefabGUID)) return null;

			string guid = variant.NailPrefabGUID!;
			string path = AssetDatabase.GUIDToAssetPath(guid);
			if (string.IsNullOrEmpty(path) || MDNailToolAssetLoader.LoadPrefabSafe(path) == null)
			{
				ResourceAutoExtractor.EnsurePrefabExtractedByGuid(guid);
				AssetDatabase.Refresh();
				path = AssetDatabase.GUIDToAssetPath(guid);
			}
			if (string.IsNullOrEmpty(path)) return null;

			GameObject? variantPrefab = MDNailToolAssetLoader.LoadPrefabSafe(path);
			if (variantPrefab == null) return null;

			// シェイプ解決は呼び出し側 (UpdateScenePreview) で一元化。ここではベース variant Prefab のみ返す
			return variantPrefab;
		}

		/// <summary>
		/// BakeBS ON時: 体のBlendShape値に基づいてプレビューネイルの位置を補間する。
		/// 各バリアントの体BlendShape重みを読み取り、ベースとバリアントの位置デルタを加算する。
		/// </summary>
		private void ApplyVariantPositionBlend(VRCAvatarDescriptor avatar, GameObject basePrefab, string nailShapeName)
		{
			Transform? previewRoot = this._scenePreviewController?.PreviewRoot;
			if (previewRoot == null) return;

			AvatarBlendShapeVariant[]? variants = this.GetBlendShapeVariants();
			if (variants == null || variants.Length == 0) return;

			var previewTransforms = previewRoot.GetComponentsInChildren<Transform>(true);
			var baseTransforms = basePrefab.GetComponentsInChildren<Transform>(true);

			foreach (var variant in variants)
			{
				if (string.IsNullOrEmpty(variant.SyncSourceSmrName)) continue;

				float weight = GetBodyBlendShapeWeight(avatar, variant);
				if (weight <= 0f) continue;

				using var variantTemporaryPrefabs = world.anlabo.mdnailtool.Editor.NailDesigns.NailPrefabBuilder.BeginTemporaryScope();
				GameObject? variantPrefab = null;
				if (variant.NailNodes != null && variant.NailNodes.Length > 0)
				{
					variantPrefab = world.anlabo.mdnailtool.Editor.NailDesigns.NailPrefabBuilder.BuildTemporaryFromNodes(variant.NailNodes, variant.Name ?? "variant");
				}
				else if (!string.IsNullOrEmpty(variant.NailPrefabGUID))
				{
					string varPath = AssetDatabase.GUIDToAssetPath(variant.NailPrefabGUID);
					if (!string.IsNullOrEmpty(varPath))
					{
						variantPrefab = MDNailToolAssetLoader.LoadPrefabSafe(varPath);
					}
				}
				if (variantPrefab == null) continue;

				variantPrefab = NailSetupProcessor.ResolveShapePrefab(variantPrefab, nailShapeName, variant.NailNodes);
				var variantTransforms = variantPrefab.GetComponentsInChildren<Transform>(true);

				// 各ネイルの位置・回転デルタを補間適用
				foreach (Transform previewNail in previewTransforms)
				{
					if (previewNail == previewRoot) continue;

					Transform? baseNail = System.Array.Find(baseTransforms, t => t.name == previewNail.name);
					Transform? variantNail = System.Array.Find(variantTransforms, t => t.name == previewNail.name);
					if (baseNail == null || variantNail == null) continue;

					Vector3 posDelta = variantNail.localPosition - baseNail.localPosition;
					previewNail.localPosition += weight * posDelta;

					Quaternion rotDelta = variantNail.localRotation * Quaternion.Inverse(baseNail.localRotation);
					previewNail.localRotation = Quaternion.Slerp(Quaternion.identity, rotDelta, weight) * previewNail.localRotation;
				}

			}
		}

		/// <summary>バリアント一覧を取得する共通メソッド</summary>
		private AvatarBlendShapeVariant[]? GetBlendShapeVariants()
		{
			var avatarVariationData = this._avatarDropDowns?.GetSelectedAvatarVariation();
			if (avatarVariationData == null) return null;

			AvatarBlendShapeVariant[]? variants = avatarVariationData.BlendShapeVariants;
			if (variants == null)
			{
				using DBShop dbShop = new();
				string avatarName = this._avatarDropDowns!.GetAvatarName();
				foreach (Shop s in dbShop.collection)
				{
					Avatar? av = s.FindAvatarByName(avatarName);
					if (av?.BlendShapeVariants != null)
					{
						variants = av.BlendShapeVariants;
						break;
					}
				}
			}
			return variants;
		}

		/// <summary>体のSMRからバリアントに対応するBlendShapeの重み（0〜1）を取得する</summary>
		private static float GetBodyBlendShapeWeight(VRCAvatarDescriptor avatar, AvatarBlendShapeVariant variant)
		{
			Transform? srcSmrTransform = FindSyncSourceSmr(avatar, variant.SyncSourceSmrName!);
			if (srcSmrTransform == null) return 0f;

			SkinnedMeshRenderer? srcSmr = srcSmrTransform.GetComponent<SkinnedMeshRenderer>();
			if (srcSmr == null || srcSmr.sharedMesh == null) return 0f;

			string normalizedName = variant.Name.Replace(" ", "").Replace("　", "");
			for (int i = 0; i < srcSmr.sharedMesh.blendShapeCount; i++)
			{
				string bsName = srcSmr.sharedMesh.GetBlendShapeName(i);
				if (bsName.Replace(" ", "").Replace("　", "") == normalizedName)
				{
					return srcSmr.GetBlendShapeWeight(i) / 100f;
				}
			}
			return 0f;
		}

		/// <summary>SyncSourceSmrNameからアバター上のSMR Transformを検索する（NailSetupProcessorと同じフォールバックロジック）</summary>
		private static Transform? FindSyncSourceSmr(VRCAvatarDescriptor avatar, string syncSourceSmrName)
		{
			var allTransforms = avatar.transform.GetComponentsInChildren<Transform>(true);

			// Step 1: 名前完全一致
			Transform? t = System.Array.Find(allTransforms, tr => tr.name == syncSourceSmrName);
			if (t != null) return t;

			// Step 2: 大文字小文字無視
			t = System.Array.Find(allTransforms, tr => string.Equals(tr.name, syncSourceSmrName, System.StringComparison.OrdinalIgnoreCase));
			if (t != null) return t;

			// Step 3: 部分一致
			t = System.Array.Find(allTransforms, tr => tr.GetComponent<SkinnedMeshRenderer>() != null
				&& (tr.name.Contains(syncSourceSmrName) || syncSourceSmrName.Contains(tr.name)));
			if (t != null) return t;

			// Step 4: BlendShapeを持つ非顔SMRから推測
			SkinnedMeshRenderer? visemeSmr = avatar.VisemeSkinnedMesh;
			return avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true)
				.Where(smr => smr != visemeSmr && smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
				.OrderByDescending(smr => smr.sharedMesh!.blendShapeCount)
				.FirstOrDefault()?.transform;
		}
	}
}
