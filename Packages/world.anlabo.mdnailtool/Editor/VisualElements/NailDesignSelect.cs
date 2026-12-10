using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using world.anlabo.mdnailtool.Editor.Entity;
using world.anlabo.mdnailtool.Editor.Language;
using world.anlabo.mdnailtool.Editor.Model;
using world.anlabo.mdnailtool.Editor.NailDesigns;

#nullable enable

namespace world.anlabo.mdnailtool.Editor.VisualElements {
	public class NailDesignSelect : VisualElement, ILocalizedElement {

		public event Action<string>? OnSelectNail;
		public event Action? OnSelectExternalNail;
		public event Action? OnSearchButtonClicked;
		public string? LatestInstalledDesignName { get; private set; }

		private readonly ScrollView _scroll;
		private readonly VisualElement _list;
		private HashSet<string> _highlighted = new();

		public NailDesignSelect() {
			this._scroll = new ScrollView(ScrollViewMode.Horizontal) {
				horizontalScrollerVisibility = ScrollerVisibility.Auto,
				verticalScrollerVisibility = ScrollerVisibility.Hidden,
				style = {
					flexGrow = 1,
					marginTop = new Length(5, LengthUnit.Pixel),
				}
			};
			this.Add(this._scroll);

			this._list = new VisualElement {
				style = {
					flexDirection = FlexDirection.Row,
				}
			};
			this._scroll.Add(this._list);

			this.Init();
		}

		public void UpdateLanguage() {
			// 旧 search button label 廃止. ヘッダ側で管理.
		}

		public void TriggerSearch() => this.OnSearchButtonClicked?.Invoke();

		public void ToggleSortMode() {
			// AvatarDropDowns と同じく GenericMenu でドロップダウン表示.
			var menu = new UnityEditor.GenericMenu();
			var current = GlobalSetting.NailDesignSort;
			void AddItem(GlobalSetting.NailDesignSortMode mode, string langKey, string fallback) {
				string label = LanguageManager.S(langKey) ?? fallback;
				menu.AddItem(new GUIContent(label), current == mode, () => {
					GlobalSetting.NailDesignSort = mode;
					this.Init();
				});
			}
			AddItem(GlobalSetting.NailDesignSortMode.UseCount, "sort_order.use_count", "着用数順");
			AddItem(GlobalSetting.NailDesignSortMode.Newest, "sort_order.newer_asc", "新着順");
			menu.ShowAsContext();
		}

		public void Init() {
			foreach (VisualElement visualElement in this._list.Children().ToArray()) {
				this._list.Remove(visualElement);
			}
			using DBNailDesign dbNailDesign = new();
			// まとめのサムネは個別のサムネに足して並べる。まとめでしか手に入らないネイルは個別のサムネを出さない
			bool IsInstalledEntry(NailDesign design) => DBNailDesignGroup.IsInstalledListEntry(dbNailDesign, design);
			List<NailDesign> entries = dbNailDesign.collection
				.Where(design => string.IsNullOrEmpty(design.ParentVariant))
				.Where(design => !DBNailDesignGroup.IsGroupOnly(design))
				.Concat(DBNailDesignGroup.CreateListEntries(dbNailDesign))
				.ToList();
			this.LatestInstalledDesignName = entries
				.Where(IsInstalledEntry)
				.OrderByDescending(design => design.EffectiveSortOrder)
				.ThenByDescending(design => design.Id)
				.Select(design => design.DesignName)
				.FirstOrDefault();
			Action<EventBase> selectNailAction = SelectNail;
			IReadOnlyDictionary<string, DateTime> lastUsedTime = GlobalSetting.DesignLastUsedTimes;
			IReadOnlyDictionary<string, int> useCounts = GlobalSetting.DesignUseCount;
			string langKey = LanguageManager.CurrentLanguageData.language;
			bool sortByNewest = GlobalSetting.NailDesignSort == GlobalSetting.NailDesignSortMode.Newest;

			if (GlobalSetting.EnableBetaFeatures) this.AddExternalNailCard();

			IOrderedEnumerable<NailDesign> ordered = entries.OrderByDescending(IsInstalledEntry);
			ordered = sortByNewest
				? ordered.ThenByDescending(d => d.EffectiveSortOrder)
				         .ThenByDescending(d => d.Id)
				         .ThenByDescending(d => DBNailDesignGroup.UseCountOf(d, useCounts))
				         .ThenByDescending(d => lastUsedTime.GetValueOrDefault(d.DesignName, DateTime.MinValue))
				: ordered.ThenByDescending(d => DBNailDesignGroup.UseCountOf(d, useCounts))
				         .ThenByDescending(d => lastUsedTime.GetValueOrDefault(d.DesignName, DateTime.MinValue))
				         .ThenByDescending(d => d.EffectiveSortOrder)
				         .ThenByDescending(d => d.Id);

			foreach (NailDesign nailDesign in ordered) {
				VisualElement nailElement = new() {
					style = {
						marginTop = new Length(5, LengthUnit.Pixel),
						marginRight = new Length(3, LengthUnit.Pixel),
						marginLeft = new Length(3, LengthUnit.Pixel),
					}
				};
				Button thumbnailButton = new() {
					style = {
						width = new Length(60, LengthUnit.Pixel),
						height = new Length(60, LengthUnit.Pixel),
						paddingTop = new Length(0, LengthUnit.Pixel),
						paddingRight = new Length(0, LengthUnit.Pixel),
						paddingBottom = new Length(0, LengthUnit.Pixel),
						paddingLeft = new Length(0, LengthUnit.Pixel),
						borderTopRightRadius = 0,
						borderBottomRightRadius = 0,
						borderBottomLeftRadius = 0,
						borderTopLeftRadius = 0,
						backgroundColor = new Color(1, 0, 1),
						marginTop = new Length(0, LengthUnit.Pixel),
						marginRight = new Length(0, LengthUnit.Pixel),
						marginBottom = new Length(0, LengthUnit.Pixel),
						marginLeft = new Length(0, LengthUnit.Pixel),
						flexShrink = 0
					},
					name = nailDesign.DesignName
				};
				nailElement.Add(thumbnailButton);
				string displayName = nailDesign.DisplayNames?.GetValueOrDefault(langKey, nailDesign.DesignName) ?? nailDesign.DesignName;
				Label nailTitle = new(displayName) {
					style = {
						width = new Length(60, LengthUnit.Pixel),
						whiteSpace = WhiteSpace.Normal,
						textOverflow = TextOverflow.Ellipsis,
						overflow = Overflow.Hidden,
					}
				};
				nailTitle.AddToClassList("main-window-nail-design-name");
				nailElement.Add(nailTitle);

				this._list.Add(nailElement);
				bool isInstalled = IsInstalledEntry(nailDesign);

				if (isInstalled) {
					thumbnailButton.name = nailDesign.DesignName;
					thumbnailButton.clickable.clickedWithEventInfo += selectNailAction;
				} else {
					thumbnailButton.SetEnabled(false);
					thumbnailButton.style.borderTopWidth = 0;
					thumbnailButton.style.borderRightWidth = 0;
					thumbnailButton.style.borderBottomWidth = 0;
					thumbnailButton.style.borderLeftWidth = 0;
				}

				Texture2D? thumbnail = MDNailToolAssetLoader.LoadThumbnail(nailDesign.ThumbnailGUID, nailDesign.DesignName);
				if (thumbnail == null) continue;

				if (isInstalled) {
					thumbnailButton.Add(new Image {
						image = thumbnail,
						pickingMode = PickingMode.Ignore
					});
				} else {
					thumbnailButton.Add(new GrayImage(thumbnail) {
						style = {
							width = new Length(60, LengthUnit.Pixel),
							height = new Length(60, LengthUnit.Pixel)
						},
						pickingMode = PickingMode.Ignore
					});
				}
			}
			this.ApplyHighlight();
		}

		// まとめて登録で選んだサムネイルに枠を付ける。null で全解除。
		public void SetHighlightedDesigns(IEnumerable<string>? designNames) {
			this._highlighted = designNames == null ? new HashSet<string>() : new HashSet<string>(designNames);
			this.ApplyHighlight();
		}

		private void ApplyHighlight() {
			Color color = new(0.24f, 0.62f, 1f);
			foreach (Button button in this._list.Query<Button>().ToList()) {
				if (string.IsNullOrEmpty(button.name) || !button.enabledSelf) continue;
				bool on = this._highlighted.Contains(button.name);
				StyleFloat width = on ? new StyleFloat(3) : new StyleFloat(StyleKeyword.Null);
				StyleColor border = on ? new StyleColor(color) : new StyleColor(StyleKeyword.Null);
				button.style.borderTopWidth = width;
				button.style.borderRightWidth = width;
				button.style.borderBottomWidth = width;
				button.style.borderLeftWidth = width;
				button.style.borderTopColor = border;
				button.style.borderRightColor = border;
				button.style.borderBottomColor = border;
				button.style.borderLeftColor = border;
			}
		}

		private void AddExternalNailCard()
		{
			VisualElement card = new();
			card.AddToClassList("mdn-external-nail-card");
			Button button = new(() => this.OnSelectExternalNail?.Invoke()) { text = "+" };
			button.AddToClassList("mdn-external-nail-card-button");
			card.Add(button);
			Label title = new(LanguageManager.S("window.external_nail_card") ?? "Set Manually");
			title.AddToClassList("main-window-nail-design-name");
			card.Add(title);
			this._list.Add(card);
		}

		private void SelectNail(EventBase evt) {
			if (evt.target is not VisualElement element) return;
			string designName = element.name;
			if (string.IsNullOrEmpty(designName)) return;
			ResourceAutoExtractor.EnsureDesignExtracted(designName);
			this.OnSelectNail?.Invoke(designName);
		}

		internal new class UxmlFactory : UxmlFactory<NailDesignSelect, UxmlTraits> { }

		internal new class UxmlTraits : VisualElement.UxmlTraits { }


		private class GrayImage : IMGUIContainer {
			private static Material? _material;

			private readonly Texture _texture;

			public GrayImage(Texture texture) {
				this._texture = texture;
				this.onGUIHandler = this.OnGUI;
				this.cullingEnabled = true;
			}

			private void OnGUI() {
				Event e = Event.current;
				if (e.type == EventType.Layout) return;
				Rect rect = this.contentRect;
				if (_material == null) {
					Shader grayShader = MDNailToolAssetLoader.LoadShader(MDNailToolDefines.GRAY_SHADER_GUID)!;
					_material = new Material(grayShader) {
						enableInstancing = true
					};
				}

				Graphics.DrawTexture(rect, this._texture, _material);
			}
		}
	}
}
