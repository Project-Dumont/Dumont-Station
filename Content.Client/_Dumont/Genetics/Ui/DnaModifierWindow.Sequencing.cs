// SPDX-License-Identifier: AGPL-3.0-or-later
using System.Linq;
using System.Numerics;
using Content.Client.Humanoid;
using Content.Client.Resources;
using Content.Shared.Genetics;
using Content.Shared.Genetics.UI;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Timing;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Dumont.Genetics.Ui;

public sealed partial class DnaModifierWindow
{
    public event Action<BoundUserInterfaceMessage>? OnGeneticMessage;
    private static readonly Color DormantGeneColor = Color.FromHex("#B57EDC");
    // Width of the lavender rim drawn around a dormant gene button.
    private const float DormantOutlineThickness = 3f;
    // Patch margin of the button skin texture, needed to keep its corners.
    private const float DormantOutlinePatchMargin = 10f;

    [Dependency] private readonly IResourceCache _resourceCache = default!;
    private readonly BoxContainer _uniqueGenes = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };
    private readonly BoxContainer _structuralGenes = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };
    private readonly BoxContainer _geneTools = new() { Orientation = BoxContainer.LayoutOrientation.Horizontal };
    // Keep the EU controls aligned with the panel's default left margin.
    private readonly BoxContainer _appearanceEditor = new()
    {
        Orientation = BoxContainer.LayoutOrientation.Vertical,
        Margin = new Thickness(0)
    };
    private readonly BoxContainer _appearancePuzzle = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };
    private readonly BoxContainer _structuralPuzzle = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };
    private string _geneSignature = string.Empty;
    private string _appearanceSignature = string.Empty;
    // Rebuild the Combine tab when its status or progress changes, not only
    // when the gene grid changes, so the progress bar animates.
    private string _combineSignature = string.Empty;
    // Remember the player's dropdown choices across the periodic UI rebuilds.
    private int? _combineFirstId;
    private int? _combineSecondId;
    private int? _puzzleToken;
    private EntityUid? _appearancePreview;
    private EntityUid? _appearancePreviewSource;

    // Layered marking categories (two or more customizations of the same
    // kind). One set of rows edits the selected slot; slot 1 is the top layer.
    // The real cap per category comes from the species' marking points.
    private const int MaxAppearanceMarkingLayers = AppearanceGene.MaxMarkingLayers;
    private readonly Dictionary<string, int> _markingSlots = new();
    private DnaModifierBoundUserInterfaceState? _lastSequencingState;
    // Live getters of the on-screen controls, keyed by field. The character
    // preview uses them to show edits before they are sequenced and injected.
    private readonly Dictionary<string, Func<string>> _previewControls = new();
    private bool _buildingAppearanceRows;

    // Every EU row shares these columns, so the controls stay aligned even
    // when a label wraps.
    private const float AppearanceControlHeight = 32f;
    private const float SequenceButtonWidth = 180f;
    private const float ValueColumnWidth = 45f;
    // Slot selector (6px gap + 78px button) and the empty placeholder that
    // keeps the column reserved on rows without a selector.
    private const float SlotColumnWidth = 84f;

    /// <summary>Pins a control to one column width.</summary>
    private static T FixedWidth<T>(T control, float width) where T : Control
    {
        control.MinWidth = control.MaxWidth = control.SetWidth = width;
        return control;
    }

    /// <summary>Pins a control to the row height without touching its width.</summary>
    private static T FixedHeight<T>(T control, float height) where T : Control
    {
        control.MinHeight = control.MaxHeight = control.SetHeight = height;
        return control;
    }

    private static T FixedSize<T>(T control, float width, float height) where T : Control
    {
        FixedWidth(control, width);
        return FixedHeight(control, height);
    }

    private bool SetScannerPreview(EntityUid source)
    {
        if (EnsureAppearancePreview(source) is not { } preview)
        {
            ClearScannerPreview();
            return false;
        }

        SubjectPreview.SetEntity(preview);
        return true;
    }

    private EntityUid? EnsureAppearancePreview(EntityUid source)
    {
        if (!_entManager.TryGetComponent<HumanoidAppearanceComponent>(source, out var sourceAppearance))
            return null;

        var preview = _appearancePreview ?? default;
        var created = false;
        if (!preview.IsValid() || !_entManager.EntityExists(preview) || _appearancePreviewSource != source)
        {
            ClearScannerPreview();
            var species = _prototypeManager.Index<SpeciesPrototype>(sourceAppearance.Species);
            preview = _entManager.SpawnEntity(species.DollPrototype, MapCoordinates.Nullspace);
            _appearancePreview = preview;
            _appearancePreviewSource = source;
            created = true;
        }

        if (!_entManager.TryGetComponent<HumanoidAppearanceComponent>(preview, out var previewAppearance) ||
            !_entManager.TryGetComponent<SpriteComponent>(preview, out var previewSprite))
            return null;

        if (created)
        {
            // This display-only entity is copied once per scanned subject.
            // Later repaints come from the DNA plus the on-screen controls
            // (see RefreshAppearancePreview), so editing the EU rows can show
            // the result before the sequence is solved and injected.
            previewAppearance.Species = sourceAppearance.Species;
            previewAppearance.Sex = sourceAppearance.Sex;
            previewAppearance.Gender = sourceAppearance.Gender;
            previewAppearance.SkinColor = sourceAppearance.SkinColor;
            previewAppearance.EyeColor = sourceAppearance.EyeColor;
            previewAppearance.MarkingSet = new MarkingSet(sourceAppearance.MarkingSet);
            previewAppearance.Height = sourceAppearance.Height;
            previewAppearance.Width = sourceAppearance.Width;
            _entManager.System<HumanoidAppearanceSystem>().UpdateSprite((preview, previewAppearance, previewSprite));
        }
        return preview;
    }

    private void ClearScannerPreview()
    {
        if (_appearancePreview is { } preview && _entManager.EntityExists(preview))
            _entManager.DeleteEntity(preview);

        _appearancePreview = null;
        _appearancePreviewSource = null;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            ClearScannerPreview();
    }

    private void InitializeSequencingUi()
    {
        UiContainer.Orientation = BoxContainer.LayoutOrientation.Vertical;
        UiContainer.AddChild(_uniqueGenes);
        UiContainer.AddChild(_appearanceEditor);
        UiContainer.AddChild(_appearancePuzzle);
        SeContainer.Orientation = BoxContainer.LayoutOrientation.Vertical;
        var revealAll = new Button
        {
            Text = "ATIVAR TODOS OS GENES (TESTE)",
            ToolTip = "Revela todos os genes e ativa todos os blocos no corpo escaneado.",
            MinWidth = 220
        };
        revealAll.OnPressed += _ => OnGeneticMessage?.Invoke(new GeneticRevealAllMessage());
        _geneTools.AddChild(revealAll);
        SeContainer.AddChild(_geneTools);
        SeContainer.AddChild(_structuralGenes);
        SeContainer.AddChild(_structuralPuzzle);
    }

    private void UpdateSequencingUi(DnaModifierBoundUserInterfaceState state)
    {
        _lastSequencingState = state;
        _geneTools.Visible = !state.Portable;
        _appearanceEditor.Visible = true;
        UiPanel.Visible = state.AppearanceFields.Count > 0;
        SePanel.Visible = state.Genes.Count > 0;
        GeneticStatusLabel.Text = state.GeneticStatus;
        var signature = string.Join("|", state.Genes.Select(g => $"{g.Number}:{g.Name}:{g.Discovered}:{g.Active}:{g.Dormant}"));
        if (_geneSignature != signature)
        {
            _geneSignature = signature;
            _structuralGenes.RemoveAllChildren();
            var grid = new GridContainer { Columns = 5, HorizontalExpand = true };
            foreach (var gene in state.Genes)
            {
                var row = new BoxContainer { Margin = new Thickness(1) };
                // Keep the gene name button directly beside its block number.
                row.AddChild(new Label { Text = $"{gene.Number}", MinWidth = 26 });
                var name = new GeneNameButton(gene.Name) { ToolTip = gene.Name, SetWidth = 105 };
                // Sequencing an unknown gene is a research action; on the
                // portable analyzer it never activates or edits the scanned target.
                name.Disabled = gene.Discovered;
                name.OnPressed += _ => OnGeneticMessage?.Invoke(new GeneticSelectMessage(gene.Number));

                if (gene.Dormant)
                    row.AddChild(CreateDormantGeneFrame(name, gene.Name));
                else
                    row.AddChild(name);

                var toggle = new Button
                {
                    Text = Loc.GetString(gene.Active ? "dna-gene-on" : "dna-gene-off"),
                    Disabled = state.Portable || !gene.Discovered || gene.Dormant,
                    ModulateSelfOverride = gene.Active ? new Color(64, 197, 108) : new Color(224, 90, 90),
                    MinWidth = 50,
                    SetWidth = 50,
                    // Keep a small visual gap between the gene name and its
                    // activation toggle without changing either control.
                    Margin = new Thickness(5, 0, 0, 0)
                };
                if (!state.Portable)
                    toggle.OnPressed += _ => OnGeneticMessage?.Invoke(new GeneticToggleMessage(gene.Number));
                row.AddChild(toggle);
                grid.AddChild(row);
            }
            _structuralGenes.AddChild(grid);
        }

        // The gene grid only changes when a gene is discovered or toggled.
        // The Combine tab, however, also needs to refresh while its progress
        // bar is running and when a result arrives.
        var combineSignature = $"{signature}|{state.CombineStatus}|{state.CombineInProgress}|{(int) (state.CombineProgress * 100f)}";
        if (_combineSignature != combineSignature)
        {
            _combineSignature = combineSignature;
            UpdateCombiner(state);
        }
        var appearanceValues = state.Unique is { } unique
            ? string.Join("|", state.AppearanceFields.Select(field =>
                $"{field}:{string.Join(string.Empty, AppearanceGene.Get(unique, field) ?? Array.Empty<string>())}"))
            : string.Empty;
        var appearanceSignature = $"{state.ScannerBody}:{state.ScannerSpecies}:{appearanceValues}";
        if (_appearanceSignature != appearanceSignature)
        {
            _appearanceSignature = appearanceSignature;
            RebuildAppearanceEditor(state);
        }
        if (_puzzleToken == state.Puzzle?.Token)
            return; // Periodic UI updates must not erase the player's answers.
        _puzzleToken = state.Puzzle?.Token;
        _appearancePuzzle.RemoveAllChildren();
        _structuralPuzzle.RemoveAllChildren();
        if (state.Puzzle is { } puzzle)
        {
            var parent = puzzle.Appearance ? _appearancePuzzle : _structuralPuzzle;
            parent.AddChild(BuildPuzzle(puzzle));
            Tabs.CurrentTab = puzzle.Appearance ? 0 : 1;
        }
    }

    /// <summary>
    /// Wraps a dormant gene button in a lavender outline. The outline reuses
    /// the button's own skin texture so it follows the same chamfered shape
    /// instead of a square frame, and the button is inset so only the rim is
    /// visible.
    /// </summary>
    private PanelContainer CreateDormantGeneFrame(GeneNameButton name, string tooltip)
    {
        var outline = new StyleBoxTexture
        {
            Texture = _resourceCache.GetTexture("/Textures/Interface/Nano/button.svg.96dpi.png"),
            Modulate = DormantGeneColor,
        };
        outline.SetPatchMargin(StyleBox.Margin.All, DormantOutlinePatchMargin);
        // Inset the actual button by the rim width, leaving only the outline.
        outline.SetContentMarginOverride(StyleBox.Margin.All, DormantOutlineThickness);

        var frame = new PanelContainer
        {
            ToolTip = tooltip,
            PanelOverride = outline,
        };
        frame.AddChild(name);
        return frame;
    }

    // Rebuilding the EU rows inside the network-state update races the
    // TabContainer measure pass and stacks the row contents on top of each
    // other when the scanner body changes while the window is open. The
    // buffer tabs hit the same race before being signature-gated. Defer the
    // rebuild to the next UI frame, outside the measure race.
    private void RebuildAppearanceEditor(DnaModifierBoundUserInterfaceState state)
    {
        // The old controls are about to be discarded, so the preview falls
        // back to the DNA values until the new ones are built.
        _previewControls.Clear();
        _buildingAppearanceRows = true;
        Timer.Spawn(0, () =>
        {
            if (Disposed)
            {
                _buildingAppearanceRows = false;
                return;
            }

            _uniqueGenes.RemoveAllChildren();
            _appearanceEditor.RemoveAllChildren();
            // Sections follow the character editor: each layered category
            // shows its marking list (with the slot selector) first and its
            // colour sliders right below it.
            foreach (var group in state.AppearanceFields
                         .GroupBy(AppearanceCategory)
                         .OrderBy(group => AppearanceSectionOrder(group.Key)))
            {
                BuildAppearanceGroup(_appearanceEditor, group.OrderBy(AppearanceFieldOrder), state);
            }
            RefreshTabsLayout();
            // New controls start from the DNA values (or the active slot), so
            // resync the doll after a rebuild (e.g. switching marking slots).
            _buildingAppearanceRows = false;
            RefreshAppearancePreview(state);
        });
    }

    private void BuildAppearanceGroup(BoxContainer parent, IEnumerable<string> fields,
        DnaModifierBoundUserInterfaceState state)
    {
        var group = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            // Keep a small gap between stacked sequence buttons so the column
            // does not look glued together.
            SeparationOverride = 3
        };
        // Extra marking layers (slots 2-3) are NOT rendered as separate rows:
        // the layered categories get one set of rows plus the "Slot" button
        // (Slot 1 is the top layer). Fields of the active slot are substituted
        // for the base ones here so every row below edits the chosen slot.
        var appearanceFields = fields
            .Where(field => !IsExtraMarkingSlotField(field))
            .Select(field =>
            {
                if (AppearanceGene.MarkingLayerInfo(field) is not { } layerInfo || layerInfo.Slot != 1)
                    return field;
                var slot = MarkingSlotOfGroup(state, layerInfo.ColorGroup);
                if (slot == 1)
                    return field;
                return IsRgbColorField(field)
                    ? AppearanceGene.MarkingColorField(layerInfo.ColorGroup, slot, field[^1])
                    : AppearanceGene.MarkingStyleField(layerInfo.ColorGroup, slot);
            })
            .ToArray();
        var colorButtonFields = appearanceFields
            .Where(IsRgbColorField)
            .GroupBy(field => field[..^1], StringComparer.Ordinal)
            .ToDictionary(colorGroup => colorGroup.Key,
                colorGroup => colorGroup.OrderBy(field => field[^1] switch { 'R' => 0, 'G' => 1, _ => 2 })
                    .ElementAt(colorGroup.Count() / 2), StringComparer.Ordinal);
        var colorControls = new Dictionary<string, Slider>();
        var dimensionControls = new Dictionary<string, Slider>();
        var dimensions = GetDimensionMetrics(state);

        float MinWidthForHeight(float height) => Math.Max(dimensions.MinWidth, height / dimensions.SizeRatio);
        float MaxWidthForHeight(float height) => Math.Min(dimensions.MaxWidth, height * dimensions.SizeRatio);
        float MinHeightForWidth(float width) => Math.Max(dimensions.MinHeight, width / dimensions.SizeRatio);
        float MaxHeightForWidth(float width) => Math.Min(dimensions.MaxHeight, width * dimensions.SizeRatio);

        void RefreshColorGroup(string field)
        {
            if (!IsRgbColorField(field))
                return;

            var prefix = field.Substring(0, field.Length - 1);
            int Channel(char channel)
            {
                // C# 14 lowers direct string + char/ToString() concatenation
                // through ReadOnlySpan<char>, which the client sandbox rejects.
                // Materializing the suffix first keeps string.Concat(string, string).
                var channelSuffix = channel.ToString();
                var channelField = prefix + channelSuffix;
                return colorControls.TryGetValue(channelField, out var slider)
                    ? (int) slider.Value
                    : ReadAppearanceValue(state, channelField, 255);
            }

            var color = new Color((byte) Channel('R'), (byte) Channel('G'), (byte) Channel('B'));
            foreach (var pair in colorControls)
            {
                if (!pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                // Keep the original slider style intact and only recolor its
                // existing green fill region.
                if (pair.Value is GeneColorSlider colorSlider)
                    colorSlider.SetFillColor(color);
            }
        }

        foreach (var field in appearanceFields)
        {
            var label = AppearanceFieldLabel(field);
            var row = new BoxContainer
            {
                Margin = new Thickness(1),
                SeparationOverride = 6,
                HorizontalExpand = true
            };
            // Keep every row on the same five columns (label, control, slot,
            // value, action). MinWidth alone lets long labels grow and pushes
            // the slider/button columns sideways. The full title also has to
            // stay inside the panel, or its first letters are clipped by the
            // row container.
            row.AddChild(FixedWidth(new Label
            {
                Text = label,
                Margin = new Thickness(0, 0, 0, 0),
                ToolTip = label
            }, 220));

            Func<string> selected;
            // Filled by the marking branch only; the shared column code below
            // reserves its width on every other row.
            OptionButton? slotSelector = null;
            // Numeric slider rows show a readout in the value column, all
            // other rows get an empty spacer so the columns stay aligned.
            Control? valueControl = null;
            if (GetAppearanceOptions(state, field) is { } markings)
            {
                var list = new ItemList
                {
                    MinSize = new Vector2(220, 64),
                    MaxSize = new Vector2(220, 96),
                    Margin = new Thickness(15, 0, 0, 0),
                    MouseFilter = _portableMode ? MouseFilterMode.Ignore : MouseFilterMode.Pass
                };
                state.AppearanceSelections.TryGetValue(field, out var currentId);
                currentId ??= string.Empty;
                var selectedValue = currentId;
                var selectedIndex = 0;
                for (var i = 0; i < markings.Count; i++)
                {
                    var id = markings[i];
                    var item = new ItemList.Item(list) { Text = MarkingLabel(id), Metadata = id };
                    if (id.Length > 0 && _prototypeManager.TryIndex<MarkingPrototype>(id, out var marking) &&
                        marking.Sprites.Count > 0)
                    {
                        item.Icon = _entManager.System<SpriteSystem>().Frame0(marking.Sprites[0]);
                    }
                    if (id.Length > 0 && id == currentId)
                        selectedIndex = i;
                    list.Add(item);
                }
                list.OnItemSelected += args =>
                {
                    if (args.ItemList[args.ItemIndex].Metadata is string id)
                    {
                        selectedValue = id;
                    }
                    RefreshAppearancePreview(state);
                };
                // Preselect the marking stored in the DNA (or "none" when the
                // slot is empty) so the list matches the scanned body.
                if (selectedIndex > 0)
                    list[selectedIndex].Selected = true;
                selected = () => selectedValue;
                row.AddChild(list);
                // One slot selector per category, right after the marking list,
                // like the character editor. Its entries are the species' own
                // limit; single-layer categories hide it.
                if (AppearanceGene.MarkingLayerInfo(field) is { } slotInfo)
                    slotSelector = CreateMarkingSlotSelector(state, slotInfo.ColorGroup);
            }
            else if (field == nameof(UniqueIdentifiersData.Gender))
            {
                var options = FixedWidth(new OptionButton
                {
                    Margin = new Thickness(15, 0, 0, 0),
                    Disabled = _portableMode
                }, 220);
                options.AddItem(Loc.GetString("dna-eu-female"), 0);
                options.AddItem(Loc.GetString("dna-eu-male"), 1);
                options.AddItem(Loc.GetString("dna-eu-neuter"), 2);
                // OptionButton does not select an item when its popup entry is
                // pressed. Initialize and update it explicitly so the label
                // always reflects the entity's stored sex and the user's
                // current choice.
                options.SelectId(ReadAppearanceValue(state, field, 2));
                selected = () => options.SelectedId.ToString();
                options.OnItemSelected += args =>
                {
                    options.SelectId(args.Id);
                    RefreshAppearancePreview(state);
                };
                row.AddChild(options);
            }
            else if (field == AppearanceGene.Name)
            {
                var input = FixedWidth(new LineEdit
                {
                    Margin = new Thickness(15, 0, 0, 0),
                    Editable = !_portableMode
                }, 220);
                input.Text = state.ScannerBodyInfo ?? string.Empty;
                selected = () => input.Text;
                row.AddChild(input);
            }
            else if (field is nameof(UniqueIdentifiersData.Height) or nameof(UniqueIdentifiersData.Width))
            {
                var isHeight = field == nameof(UniqueIdentifiersData.Height);
                var ratio = ReadAppearanceValue(state, field, 200) / 100f;
                var currentHeight = ReadAppearanceValue(state, nameof(UniqueIdentifiersData.Height), 200) / 100f;
                var currentWidth = ReadAppearanceValue(state, nameof(UniqueIdentifiersData.Width), 200) / 100f;
                var minRatio = isHeight ? dimensions.MinHeight : dimensions.MinWidth;
                var maxRatio = isHeight ? dimensions.MaxHeight : dimensions.MaxWidth;
                if (isHeight)
                {
                    minRatio = MinHeightForWidth(currentWidth);
                    maxRatio = MaxHeightForWidth(currentWidth);
                }
                else
                {
                    minRatio = MinWidthForHeight(currentHeight);
                    maxRatio = MaxWidthForHeight(currentHeight);
                }
                var minValue = isHeight
                    ? dimensions.AverageHeight * minRatio
                    : dimensions.BaseMass * (currentHeight + minRatio) / 2f;
                var maxValue = isHeight
                    ? dimensions.AverageHeight * maxRatio
                    : dimensions.BaseMass * (currentHeight + maxRatio) / 2f;
                var physicalValue = isHeight
                    ? dimensions.AverageHeight * ratio
                    : dimensions.BaseMass * (currentHeight + ratio) / 2f;
                var slider = FixedSize(new GeneColorSlider
                {
                    MinValue = minValue,
                    MaxValue = Math.Max(minValue + 1, maxValue),
                    Margin = new Thickness(15, 0, 0, 0),
                    Disabled = _portableMode
                }, 220, AppearanceControlHeight);
                slider.Value = Math.Clamp(physicalValue, slider.MinValue, slider.MaxValue);
                var value = FixedWidth(new Label
                {
                    Text = $"{(int) MathF.Round(physicalValue)} {(isHeight ? "cm" : "kg") }"
                }, ValueColumnWidth);
                dimensionControls[field] = slider;
                slider.OnValueChanged += args =>
                {
                    value.Text = $"{(int) MathF.Round(args.Value)} {(isHeight ? "cm" : "kg")}";
                    if (isHeight && dimensionControls.TryGetValue(nameof(UniqueIdentifiersData.Width), out var weightSlider))
                    {
                        var heightRatio = args.Value / dimensions.AverageHeight;
                        var widthMin = dimensions.BaseMass * (heightRatio + MinWidthForHeight(heightRatio)) / 2f;
                        var widthMax = dimensions.BaseMass * (heightRatio + MaxWidthForHeight(heightRatio)) / 2f;
                        weightSlider.MinValue = widthMin;
                        weightSlider.MaxValue = Math.Max(widthMin + 1, widthMax);
                    }
                    else if (!isHeight)
                    {
                        var selectedHeightSlider = dimensionControls[nameof(UniqueIdentifiersData.Height)];
                        var selectedHeightRatio = selectedHeightSlider.Value / dimensions.AverageHeight;
                        var widthRatio = 2f * args.Value / dimensions.BaseMass - selectedHeightRatio;
                        var heightMin = dimensions.AverageHeight * MinHeightForWidth(widthRatio);
                        var heightMax = dimensions.AverageHeight * MaxHeightForWidth(widthRatio);
                        selectedHeightSlider.MinValue = heightMin;
                        selectedHeightSlider.MaxValue = Math.Max(heightMin + 1, heightMax);
                    }
                    RefreshAppearancePreview(state);
                };
                selected = () =>
                {
                    var selectedHeight = dimensionControls[nameof(UniqueIdentifiersData.Height)].Value / dimensions.AverageHeight;
                    var selectedWeight = dimensionControls[nameof(UniqueIdentifiersData.Width)].Value;
                    var widthRatio = 2f * selectedWeight / dimensions.BaseMass - selectedHeight;
                    var ratioValue = isHeight ? selectedHeight : widthRatio;
                    return Math.Clamp((int) MathF.Round(ratioValue * 100f),
                        (int) MathF.Ceiling(minRatio * 100f), (int) MathF.Floor(maxRatio * 100f)).ToString("D3");
                };
                row.AddChild(slider);
                valueControl = value;
            }
            else
            {
                var max = field == nameof(UniqueIdentifiersData.SkinTone) ? 100 : 255;
                var current = ReadAppearanceValue(state, field, max);
                var slider = FixedSize(new GeneColorSlider
                {
                    MinValue = 0,
                    MaxValue = max,
                    Margin = new Thickness(15, 0, 0, 0),
                    Disabled = _portableMode,
                }, 220, AppearanceControlHeight);
                var value = FixedWidth(new Label { Text = current.ToString() }, ValueColumnWidth);
                slider.Value = current;
                if (IsRgbColorField(field))
                    colorControls[field] = slider;
                else if (field == nameof(UniqueIdentifiersData.SkinTone))
                    slider.SetFillColor(SkinToneToColor((int) slider.Value));
                slider.OnValueChanged += args =>
                {
                    value.Text = ((int) args.Value).ToString();
                    if (IsRgbColorField(field))
                        RefreshColorGroup(field);
                    else if (field == nameof(UniqueIdentifiersData.SkinTone))
                        slider.SetFillColor(SkinToneToColor((int) args.Value));
                    RefreshAppearancePreview(state);
                };
                selected = () => ((int) slider.Value).ToString();
                row.AddChild(slider);
                valueControl = value;
            }

            // Shared slot and value columns: reserving both keeps the action
            // column on the same vertical line for every row, with or without
            // a slot selector. Slider rows put the numeric readout first so it
            // sits right next to the slider instead of across the empty slot
            // column, while marking rows keep the slot selector beside the
            // list. Both columns are fixed, so the action column stays aligned.
            var slotColumn = FixedSize(new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                VerticalAlignment = Control.VAlignment.Center
            }, SlotColumnWidth, AppearanceControlHeight);
            if (slotSelector != null)
                slotColumn.AddChild(slotSelector);
            var valueColumn = valueControl ?? CreateAppearanceValueSpacer(AppearanceControlHeight);
            if (slotSelector != null)
            {
                row.AddChild(slotColumn);
                row.AddChild(valueColumn);
            }
            else
            {
                row.AddChild(valueColumn);
                row.AddChild(slotColumn);
            }

            var hasSequenceButton = !IsRgbColorField(field)
                ? field != nameof(UniqueIdentifiersData.Width)
                : colorButtonFields.TryGetValue(field[..^1], out var centerField) && centerField == field;
            if (hasSequenceButton)
            {
                var apply = FixedSize(new Button
                {
                    Text = Loc.GetString("dna-eu-sequence"),
                    HorizontalAlignment = Control.HAlignment.Center,
                    VerticalAlignment = Control.VAlignment.Center,
                    Disabled = _portableMode
                }, SequenceButtonWidth, AppearanceControlHeight);
                if (IsRgbColorField(field))
                {
                    var prefix = field[..^1];
                    apply.OnPressed += _ =>
                    {
                        var fieldsToSequence = new[] { prefix + "R", prefix + "G", prefix + "B" }
                            .Where(colorControls.ContainsKey)
                            .ToArray();
                        var valuesToSequence = fieldsToSequence
                            .Select(channel => ((int) colorControls[channel].Value).ToString())
                            .ToArray();
                        OnGeneticMessage?.Invoke(new GeneticAppearanceGroupMessage(fieldsToSequence, valuesToSequence));
                    };
                }
                else
                {
                    apply.OnPressed += _ =>
                    {
                        if (field == nameof(UniqueIdentifiersData.Height))
                        {
                            var fieldsToSequence = new[]
                            {
                                nameof(UniqueIdentifiersData.Height), nameof(UniqueIdentifiersData.Width)
                            };
                            OnGeneticMessage?.Invoke(new GeneticAppearanceGroupMessage(fieldsToSequence,
                                fieldsToSequence.Select(dimension =>
                                {
                                    var heightRatio = dimensionControls[nameof(UniqueIdentifiersData.Height)].Value / dimensions.AverageHeight;
                                    var weight = dimensionControls[nameof(UniqueIdentifiersData.Width)].Value;
                                    var widthRatio = Math.Clamp(2f * weight / dimensions.BaseMass - heightRatio,
                                        MinWidthForHeight(heightRatio), MaxWidthForHeight(heightRatio));
                                    heightRatio = Math.Clamp(heightRatio, MinHeightForWidth(widthRatio), MaxHeightForWidth(widthRatio));
                                    var ratio = dimension == nameof(UniqueIdentifiersData.Height) ? heightRatio : widthRatio;
                                    return Math.Clamp((int) MathF.Round(ratio * 100f), 50, 200).ToString("D3");
                                }).ToArray()));
                            return;
                        }
                        if (field == nameof(UniqueIdentifiersData.Width))
                            return;
                        var selectedValue = selected();
                        OnGeneticMessage?.Invoke(new GeneticAppearanceMessage(field, selectedValue));
                    };
                }
                // Fixed action column with the button centered. Height/weight
                // share this single button, which now sits on the Height row;
                // every row keeps the same action column so all of them line
                // up on one vertical axis.
                var actionColumn = FixedSize(new CenterContainer
                {
                    VerticalAlignment = Control.VAlignment.Center
                }, SequenceButtonWidth, AppearanceControlHeight);
                actionColumn.AddChild(apply);
                row.AddChild(actionColumn);
            }
            else
            {
                // Keep the action column reserved on RGB rows whose channels
                // share the single sequence button centered on the middle
                // channel, and on width rows that reuse the height button.
                row.AddChild(FixedSize(new Control(), SequenceButtonWidth, AppearanceControlHeight));
            }
            _previewControls[field] = selected;
            group.AddChild(row);
        }

        foreach (var field in colorControls.Keys.ToArray())
            RefreshColorGroup(field);

        parent.AddChild(group);
    }

    private static Control CreateAppearanceValueSpacer(float height)
    {
        // Same 45px column as the numeric value labels, so the sequence
        // buttons all start on one vertical line.
        return FixedSize(new Control(), ValueColumnWidth, height);
    }

    /// <summary>
    /// Repaints the character doll from the DNA plus whatever the player has
    /// selected in the rows right now, so the preview follows the controls
    /// before the edit is sequenced.
    /// </summary>
    private void RefreshAppearancePreview(DnaModifierBoundUserInterfaceState state)
    {
        // Controls fire selection events while the rows are being built; the
        // rebuild resyncs the preview once everything is in place.
        if (_buildingAppearanceRows)
            return;

        if (state.Unique is null || _appearancePreview is not { } preview ||
            !_entManager.EntityExists(preview) ||
            !_entManager.TryGetComponent<HumanoidAppearanceComponent>(preview, out var appearance) ||
            !_entManager.TryGetComponent<SpriteComponent>(preview, out var sprite) ||
            !_prototypeManager.TryIndex(appearance.Species, out var species))
            return;

        var oldSkin = appearance.SkinColor;
        switch (species.SkinColoration)
        {
            case HumanoidSkinColor.HumanToned:
                appearance.SkinColor = SkinToneToColor(PreviewChannel(state, nameof(UniqueIdentifiersData.SkinTone), 100));
                break;
            case HumanoidSkinColor.Hues:
            case HumanoidSkinColor.TintedHues:
            case HumanoidSkinColor.VoxFeathers:
            case HumanoidSkinColor.AnimalFur:
                var skin = PreviewColor(state,
                    nameof(UniqueIdentifiersData.FurColorR),
                    nameof(UniqueIdentifiersData.FurColorG),
                    nameof(UniqueIdentifiersData.FurColorB));
                if (species.SkinColoration == HumanoidSkinColor.AnimalFur)
                    skin = SkinColor.ClosestAnimalFurColor(skin);
                appearance.SkinColor = skin;
                break;
        }

        // Custom base layers bake the skin colour, so rendering ignores
        // SkinColor for them (same workaround the server does for body parts).
        if (oldSkin != appearance.SkinColor)
        {
            foreach (var (layer, info) in appearance.CustomBaseLayers)
            {
                if (info.Color is { } color && color != appearance.SkinColor)
                    appearance.CustomBaseLayers[layer] = info with { Color = appearance.SkinColor };
            }
        }

        appearance.EyeColor = PreviewColor(state,
            nameof(UniqueIdentifiersData.EyeColorR),
            nameof(UniqueIdentifiersData.EyeColorG),
            nameof(UniqueIdentifiersData.EyeColorB));

        // Gender encodes the sex, with the same ranges the server decodes.
        var gender = PreviewChannel(state, nameof(UniqueIdentifiersData.Gender), 2);
        (appearance.Gender, appearance.Sex) = gender switch
        {
            0 => (Gender.Female, Sex.Female),
            1 => (Gender.Male, Sex.Male),
            _ => (Gender.Neuter, Sex.Unsexed)
        };

        ApplyPreviewMarkings(state, appearance, MarkingCategories.Hair,
            new (string StyleField, string ColorBase, string? SecondaryColorBase)[]
            {
                (nameof(UniqueIdentifiersData.HairStyle),
                    nameof(UniqueIdentifiersData.HairColorR)[..^1],
                    nameof(UniqueIdentifiersData.SecondaryHairColorR)[..^1])
            });
        ApplyPreviewMarkings(state, appearance, MarkingCategories.FacialHair,
            new (string StyleField, string ColorBase, string? SecondaryColorBase)[]
            {
                (nameof(UniqueIdentifiersData.BeardStyle),
                    nameof(UniqueIdentifiersData.BeardColorR)[..^1], null)
            });

        foreach (var (colorGroup, _) in AppearanceGene.MarkingLayerGroups)
        {
            if (AppearanceGene.MarkingCategoryOfColorGroup(colorGroup) is not { } category)
                continue;

            var layers = new List<(string StyleField, string ColorBase, string? SecondaryColorBase)>();
            var limit = MarkingSlotLimit(state, colorGroup);
            for (var slot = 1; slot <= limit; slot++)
            {
                var colorBase = AppearanceGene.MarkingColorField(colorGroup, slot, 'R')[..^1];
                layers.Add((AppearanceGene.MarkingStyleField(colorGroup, slot), colorBase, null));
            }

            ApplyPreviewMarkings(state, appearance, category, layers);
        }

        var humanoid = _entManager.System<HumanoidAppearanceSystem>();
        humanoid.SetScale(preview,
            new Vector2(PreviewChannel(state, nameof(UniqueIdentifiersData.Width), 200) / 100f,
                PreviewChannel(state, nameof(UniqueIdentifiersData.Height), 200) / 100f),
            false, appearance);
        humanoid.UpdateSprite((preview, appearance, sprite));
    }

    /// <summary>
    /// Replaces one category of the doll's markings with the layers held in
    /// the DNA and the on-screen rows. Categories without any selection data
    /// keep whatever the scanned body had (e.g. forced default markings).
    /// </summary>
    private void ApplyPreviewMarkings(
        DnaModifierBoundUserInterfaceState state,
        HumanoidAppearanceComponent appearance,
        MarkingCategories category,
        IReadOnlyList<(string StyleField, string ColorBase, string? SecondaryColorBase)> layers)
    {
        var selected = new List<(string Id, string ColorBase, string? SecondaryColorBase)>();
        var known = false;
        foreach (var layer in layers)
        {
            var id = PreviewStyle(state, layer.StyleField);
            if (id is null)
                continue;

            known = true;
            if (id.Length > 0)
                selected.Add((id, layer.ColorBase, layer.SecondaryColorBase));
        }

        if (!known)
            return;

        appearance.MarkingSet.RemoveCategory(category);
        foreach (var (id, colorBase, secondaryColorBase) in selected)
        {
            if (!_prototypeManager.TryIndex<MarkingPrototype>(id, out var prototype) ||
                prototype.MarkingCategory != category || prototype.Sprites.Count == 0)
                continue;

            var marking = prototype.AsMarking();
            var mainColor = PreviewColor(state, colorBase + "R", colorBase + "G", colorBase + "B");
            for (var i = 0; i < prototype.Sprites.Count; i++)
                marking.SetColor(i, mainColor);

            if (secondaryColorBase is { } secondaryBase && prototype.Sprites.Count > 1)
            {
                var secondaryColor = PreviewColor(state,
                    secondaryBase + "R", secondaryBase + "G", secondaryBase + "B");
                for (var i = 1; i < prototype.Sprites.Count; i++)
                    marking.SetColor(i, secondaryColor);
            }

            appearance.MarkingSet.AddBack(category, marking);
        }
    }

    /// <summary>Selected marking of a style field, or null when the field is
    /// neither on screen nor present in the DNA.</summary>
    private string? PreviewStyle(DnaModifierBoundUserInterfaceState state, string field)
    {
        // Style rows must be backed by a marking list. When the state carries
        // no options (for example a sample without a known species) the row is
        // a slider whose number is not a marking id; treating it as one would
        // wipe the markings copied from the scanned body.
        if (GetAppearanceOptions(state, field) is null && !state.AppearanceSelections.ContainsKey(field))
            return null;

        if (_previewControls.TryGetValue(field, out var getter))
            return getter();

        return state.AppearanceSelections.TryGetValue(field, out var id) ? id : null;
    }

    private int PreviewChannel(DnaModifierBoundUserInterfaceState state, string field, int max)
    {
        if (_previewControls.TryGetValue(field, out var getter) && int.TryParse(getter(), out var pending))
            return Math.Clamp(pending, 0, max);

        return ReadAppearanceValue(state, field, max);
    }

    private Color PreviewColor(DnaModifierBoundUserInterfaceState state, string red, string green, string blue)
        => new(PreviewChannel(state, red, 255) / 255f,
            PreviewChannel(state, green, 255) / 255f,
            PreviewChannel(state, blue, 255) / 255f);

    private (float AverageHeight, float MinHeight, float MaxHeight,
        float MinWidth, float MaxWidth, float SizeRatio, float BaseMass) GetDimensionMetrics(DnaModifierBoundUserInterfaceState state)
    {
        const float defaultMass = 71f;
        var defaults = (176.1f, 0.8f, 1.2f, 0.85f, 1.15f, 1.2f, defaultMass);
        if (state.ScannerBody is not { } netBody || !_entManager.TryGetEntity(netBody, out EntityUid? subject) ||
            subject is not { } subjectEntity || !_entManager.TryGetComponent<HumanoidAppearanceComponent>(subjectEntity, out var appearance) ||
            !_prototypeManager.TryIndex(appearance.Species, out SpeciesPrototype? species) || species == null)
            return defaults;

        var baseMass = defaultMass;
        if (_prototypeManager.Index(species.Prototype).TryGetComponent<FixturesComponent>(out var fixtures, _entManager.ComponentFactory) &&
            fixtures.Fixtures.TryGetValue("fix1", out var fixture))
            baseMass = FixtureSystem.GetMassData(fixture.Shape, fixture.Density).Mass;

        return (species.AverageHeight, species.MinHeight, species.MaxHeight,
            species.MinWidth, species.MaxWidth, species.SizeRatio, baseMass);
    }

    private static bool IsExtraMarkingSlotField(string field)
        => AppearanceGene.MarkingLayerInfo(field) is { } info && info.Slot > 1;

    private static bool IsMarkingStyleField(string field)
        => AppearanceGene.IsMarkingStyleField(field);

    /// <summary>
    /// Localized label of an appearance field. Extra marking slots reuse the
    /// base label plus a layer suffix (e.g. "Head horns (Layer 2)") instead of
    /// needing one FTL key per slot.
    /// </summary>
    private static string AppearanceFieldLabel(string field)
    {
        if (AppearanceGene.MarkingLayerInfo(field) is { Slot: > 1 } info)
        {
            var baseLabel = Loc.GetString("dna-eu-" + AppearanceGene.MarkingStyleField(info.ColorGroup, 1));
            return $"{baseLabel} ({Loc.GetString("dna-eu-layer", ("layer", info.Slot))})";
        }

        return Loc.GetString("dna-eu-" + field);
    }

    /// <summary>Display name of a marking option, falling back to the
    /// prototype name when the locale has no `marking-&lt;id&gt;` entry.</summary>
    private string MarkingLabel(string id)
    {
        if (id.Length == 0)
            return Loc.GetString("dna-eu-none");

        if (Loc.TryGetString($"marking-{id}", out var localized))
            return localized;

        return _prototypeManager.TryIndex<MarkingPrototype>(id, out var marking) ? marking.Name : id;
    }

    /// <summary>Label of a color group, adding a layer suffix for the slot
    /// groups (e.g. "BodyMarkingColor2").</summary>
    private static string AppearanceGroupLabel(string group)
    {
        if (group.Length > 1 && char.IsDigit(group[^1]) &&
            int.TryParse(group[^1].ToString(), out var slot))
        {
            var baseLabel = Loc.GetString("dna-eu-" + group[..^1]);
            return $"{baseLabel} ({Loc.GetString("dna-eu-layer", ("layer", slot))})";
        }

        return Loc.GetString("dna-eu-" + group);
    }

    /// <summary>Stacked layers the species allows for a marked group.</summary>
    private static int MarkingSlotLimit(DnaModifierBoundUserInterfaceState state, string colorGroup)
        => state.AppearanceMarkingSlots.TryGetValue(colorGroup, out var limit)
            ? Math.Clamp(limit, 1, MaxAppearanceMarkingLayers)
            : 1;

    /// <summary>
    /// Marking options of a style field. Extra layer slots share the list of
    /// their base category, so the server only has to send it once.
    /// </summary>
    private static List<string>? GetAppearanceOptions(DnaModifierBoundUserInterfaceState state, string field)
    {
        if (state.AppearanceOptions.TryGetValue(field, out var options))
            return options;

        // Only style rows list markings; colour channels must stay sliders.
        if (!AppearanceGene.IsMarkingStyleField(field))
            return null;

        if (AppearanceGene.MarkingLayerInfo(field) is { } info)
        {
            var baseField = AppearanceGene.MarkingStyleField(info.ColorGroup, 1);
            return state.AppearanceOptions.GetValueOrDefault(baseField);
        }

        return null;
    }

    private int MarkingSlotOfGroup(DnaModifierBoundUserInterfaceState state, string colorGroup)
    {
        var limit = MarkingSlotLimit(state, colorGroup);
        return _markingSlots.TryGetValue(colorGroup, out var slot) ? Math.Clamp(slot, 1, limit) : 1;
    }

    /// <summary>
    /// Slot selector of a layered marking category, listing one entry per
    /// layer the species accepts. Returns null for single-layer categories, so
    /// the marking row shows only the texture list.
    /// </summary>
    private OptionButton? CreateMarkingSlotSelector(DnaModifierBoundUserInterfaceState state, string colorGroup)
    {
        var limit = MarkingSlotLimit(state, colorGroup);
        if (limit <= 1)
            return null;

        var selector = FixedSize(new OptionButton
        {
            Disabled = _portableMode,
            Margin = new Thickness(6, 0, 0, 0),
            ToolTip = $"{Loc.GetString("dna-eu-slot")} 1-{limit}"
        }, 78, AppearanceControlHeight);
        for (var slot = 1; slot <= limit; slot++)
            selector.AddItem($"{Loc.GetString("dna-eu-slot")} {slot}", slot);
        selector.SelectId(MarkingSlotOfGroup(state, colorGroup));
        selector.OnItemSelected += args =>
        {
            _markingSlots[colorGroup] = args.Id;
            RebuildAppearanceEditor(_lastSequencingState!);
        };
        return selector;
    }

    private static int ReadAppearanceValue(DnaModifierBoundUserInterfaceState state, string field, int max)
    {
        if (state.Unique is null || AppearanceGene.Get(state.Unique, field) is not { Length: > 0 } value)
            return field is nameof(UniqueIdentifiersData.Height) or nameof(UniqueIdentifiersData.Width) ? 100 : 0;

        if (field == nameof(UniqueIdentifiersData.Gender))
        {
            if (value.Length < 3)
                return 0;
            var gender = (TryHexDigit(value[0]), TryHexDigit(value[1]), TryHexDigit(value[2]));
            return gender switch
            {
                ( <= 0x5, <= 0x7, <= 0x3) => 0,
                ( < 0x8, <= 0x7, < 0x9) => 1,
                ( >= 0x8, >= 0x7, >= 0x9) => 2,
                _ => 0
            };
        }

        if (field == nameof(UniqueIdentifiersData.SkinTone))
        {
            var tone = value.Length >= 3 && value[0] == "1"
                ? 100
                : value.Length >= 3 ? TryHexDigit(value[1]) * 10 + TryHexDigit(value[2]) : 0;
            return Math.Clamp(tone, 0, max);
        }

        if (field is nameof(UniqueIdentifiersData.Height) or nameof(UniqueIdentifiersData.Width))
            return Math.Clamp(int.TryParse(string.Concat(value), out var scale) ? scale : 100, 50, 200);

        var encoded = value.Length >= 2 ? string.Concat(value[0], value[1]) : value[0];
        return Math.Clamp(int.TryParse(encoded, System.Globalization.NumberStyles.HexNumber, null, out var parsed)
            ? parsed : 0, 0, max);
    }

    private static bool IsColorField(string field)
        => field.Contains("Color", StringComparison.Ordinal) || field == nameof(UniqueIdentifiersData.SkinTone);

    private static bool IsRgbColorField(string field)
        => IsColorField(field) && field.Length > 0 && (field[^1] is 'R' or 'G' or 'B')
           && field != nameof(UniqueIdentifiersData.SkinTone);

    private static int TryHexDigit(string value)
        => int.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out var digit) ? digit : 0;

    private static Color SkinToneToColor(int toneValue)
        => SkinColor.HumanSkinTone(Math.Clamp(toneValue, 0, 100));

    private static string AppearanceCategory(string field)
    {
        if (field == AppearanceGene.Name || field == nameof(UniqueIdentifiersData.Gender))
            return "identity";
        // Layered categories get their own section, holding both the marking
        // list and its colour channels, so the list can come first.
        if (AppearanceGene.MarkingLayerInfo(field) is { } info)
            return "marking:" + info.ColorGroup;
        if (field.Contains("Hair") || field.Contains("Beard") ||
            field == nameof(UniqueIdentifiersData.HairStyle) || field == nameof(UniqueIdentifiersData.BeardStyle))
            return "hair";
        if (field.Contains("Eye") || field.Contains("Skin") || field.Contains("Fur"))
            return "colors";
        return "details";
    }

    /// <summary>Order of the appearance sections inside the panel.</summary>
    private static int AppearanceSectionOrder(string category)
    {
        if (category == "identity")
            return 0;
        if (category == "hair")
            return 1;
        if (category.StartsWith("marking:", StringComparison.Ordinal))
        {
            var colorGroup = category["marking:".Length..];
            for (var i = 0; i < AppearanceGene.MarkingLayerGroups.Length; i++)
            {
                if (AppearanceGene.MarkingLayerGroups[i].ColorGroup == colorGroup)
                    return 2 + i;
            }

            return 2;
        }

        if (category == "colors")
            return 2 + AppearanceGene.MarkingLayerGroups.Length;
        return 3 + AppearanceGene.MarkingLayerGroups.Length;
    }

    /// <summary>Within a section, marking lists come before colour sliders.</summary>
    private static int AppearanceFieldOrder(string field)
    {
        if (field == AppearanceGene.Name)
            return 0;
        return field.EndsWith("Style", StringComparison.Ordinal) ? 1 : 2;
    }

    private static Color? BaseColor(char nucleotide) => nucleotide switch
    {
        'A' or 'T' => new Color(27, 150, 56),
        'G' or 'C' => new Color(28, 113, 177),
        _ => null
    };

    // Trauma's two strands, fixed known bases, cycling unknown bases, submit and reset.
    private BoxContainer BuildPuzzle(GeneticPuzzleState puzzle)
    {
        var container = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        container.AddChild(new Label { Text = puzzle.Title });
        var answer = puzzle.Original.ToCharArray();
        var grid = new GridContainer { Columns = answer.Length / 2 };
        var submit = new Button { Text = Loc.GetString("dna-sequence-submit"), Disabled = true, Visible = !puzzle.ReadOnly };
        var buttons = new List<Button>();
        for (var i = 0; i < answer.Length; i++)
        {
            var index = i;
            var button = new Button { Text = answer[i].ToString(), Disabled = puzzle.ReadOnly || puzzle.Original[i] != 'X', MinWidth = 32 };
            void UpdateButtonColor() => button.ModulateSelfOverride = BaseColor(answer[index]);
            void Cycle(int direction)
            {
                const string bases = "XACGT";
                answer[index] = bases[(bases.IndexOf(answer[index]) + direction + bases.Length) % bases.Length];
                button.Text = answer[index].ToString();
                UpdateButtonColor();
                submit.Disabled = answer.Contains('X');
            }
            UpdateButtonColor();
            button.OnPressed += _ => Cycle(1);
            button.OnKeyBindDown += args =>
            {
                if (!button.Disabled && args.Function == Robust.Shared.Input.EngineKeyFunctions.UIRightClick)
                    Cycle(-1);
            };
            buttons.Add(button);
            grid.AddChild(button);
        }
        container.AddChild(grid);
        container.AddChild(new Label { Text = Loc.GetString("dna-sequence-instructions") });
        submit.OnPressed += _ =>
        {
            submit.Disabled = true;
            OnGeneticMessage?.Invoke(new GeneticSubmitMessage(puzzle.Token, new string(answer)));
        };
        var reset = new Button { Text = Loc.GetString("dna-sequence-reset"), Visible = !puzzle.ReadOnly };
        reset.OnPressed += _ =>
        {
            // Keep bases already filled by the player; only unfinished gaps remain X.
            for (var i = 0; i < buttons.Count; i++)
            {
                buttons[i].Text = answer[i].ToString();
                buttons[i].ModulateSelfOverride = BaseColor(answer[i]);
            }
            submit.Disabled = answer.Contains('X');
        };
        if (!puzzle.ReadOnly)
            container.AddChild(new BoxContainer { Children = { submit, reset } });
        return container;
    }

    private void UpdateCombiner(DnaModifierBoundUserInterfaceState state)
    {
        CombineContainer.RemoveAllChildren();

        var title = new Label
        {
            Text = Loc.GetString("dna-combine-title"),
            StyleClasses = { "LabelBig" }
        };
        CombineContainer.AddChild(title);
        CombineContainer.AddChild(new Label
        {
            Text = Loc.GetString("dna-combine-instructions"),
            StyleClasses = { "LabelSubText" },
            HorizontalExpand = true
        });
        // The result of the last combination is reported inside the tab
        // itself: on success it names which block (EE) received the gene.
        if (!string.IsNullOrWhiteSpace(state.CombineStatus))
        {
            CombineContainer.AddChild(new Label
            {
                Text = state.CombineStatus,
                StyleClasses = { "LabelSubText" },
                HorizontalExpand = true
            });
        }

        // A combination runs for CombineDuration on the server. While it is in
        // progress, show the progress bar and keep the selectors locked.
        if (state.CombineInProgress)
        {
            CombineContainer.AddChild(new ProgressBar
            {
                MinValue = 0f,
                MaxValue = 1f,
                Value = Math.Clamp(state.CombineProgress, 0f, 1f),
                HorizontalExpand = true,
                MinSize = new Vector2(0, 18)
            });
            CombineContainer.AddChild(new Label
            {
                Text = Loc.GetString("dna-combine-progress",
                    ("seconds", (int) Math.Ceiling(Math.Max(0f, state.CombineRemaining)))),
                StyleClasses = { "LabelSubText" },
                HorizontalExpand = true
            });
        }

        var known = state.Genes.Where(g => g.Discovered).ToList();
        if (known.Count < 2)
        {
            // Do not present empty selectors before the round has revealed
            // enough genes to make a combination possible.
            CombineContainer.AddChild(new Label
            {
                Text = Loc.GetString("dna-combine-requires-discovered"),
                StyleClasses = { "LabelSubText" }
            });
            return;
        }

        var first = FixedWidth(new OptionButton(), 250);
        var second = FixedWidth(new OptionButton(), 250);
        foreach (var gene in known)
        {
            first.AddItem($"{gene.Number} : {gene.Name}", gene.Number);
            second.AddItem($"{gene.Number} : {gene.Name}", gene.Number);
        }
        // Restore the player's previous choices after a periodic rebuild.
        if (_combineFirstId is { } firstId)
            first.TrySelectId(firstId);
        if (_combineSecondId is { } secondId)
            second.TrySelectId(secondId);
        first.Disabled = state.CombineInProgress;
        second.Disabled = state.CombineInProgress;
        first.OnItemSelected += args =>
        {
            first.SelectId(args.Id);
            _combineFirstId = args.Id;
        };
        second.OnItemSelected += args =>
        {
            second.SelectId(args.Id);
            _combineSecondId = args.Id;
        };

        BoxContainer Column(string label, OptionButton selector)
        {
            var column = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
            column.AddChild(new Label { Text = Loc.GetString(label) });
            column.AddChild(selector);
            return column;
        }

        var combine = new Button
        {
            Text = Loc.GetString("dna-combine-action"),
            Disabled = state.CombineInProgress || known.Count < 2,
            MinWidth = 170,
            VerticalAlignment = VAlignment.Center
        };
        if (!state.CombineInProgress)
            combine.OnPressed += _ => OnGeneticMessage?.Invoke(new GeneticCombineMessage(first.SelectedId, second.SelectedId));

        var controls = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 12,
            HorizontalExpand = true
        };
        controls.AddChild(Column("dna-combine-first", first));
        controls.AddChild(Column("dna-combine-second", second));
        controls.AddChild(combine);
        CombineContainer.AddChild(controls);
    }

    private sealed class GeneColorSlider : Slider
    {
        private Color? _fillColor;

        public void SetFillColor(Color color)
        {
            _fillColor = color;
            ApplyFillColor();
        }

        protected override void StylePropertiesChanged()
        {
            base.StylePropertiesChanged();
            ApplyFillColor();
        }

        private void ApplyFillColor()
        {
            if (_fillColor is not { } color ||
                !TryGetStyleProperty<StyleBox>(StylePropertyFill, out var style) ||
                style is not StyleBoxTexture texture)
                return;

            // Clone the stylesheet texture style so texture, margins, borders,
            // sizing and every other original property remain unchanged.
            FillStyleBoxOverride = new StyleBoxTexture(texture) { Modulate = color };
        }
    }

    private sealed class GeneNameButton : Button
    {
        private const float NameButtonWidth = 105f;
        private const float ScrollSpeed = 20f;
        private const float PauseAtEdge = 0.25f;
        // Keep the text viewport a fraction of a pixel inside the button
        // content box while retaining the original button dimensions.
        // The viewport itself clips every glyph, including antialiased accents.
        private const float SafetyMargin = 0.2f;

        private float _scrollOffset;
        private float _pause;
        private int _direction = -1;
        private float _labelOriginX;
        private float _textWidth;
        private float _overflow;
        private float _lastViewportWidth;
        private bool _metricsReady;
        private bool _hovered;
        private readonly bool _centerName;

        private static int CountTextElements(string text)
        {
            var count = 0;
            foreach (var rune in text.EnumerateRunes())
            {
                var category = System.Text.Rune.GetUnicodeCategory(rune);
                if (category is System.Globalization.UnicodeCategory.NonSpacingMark or
                    System.Globalization.UnicodeCategory.SpacingCombiningMark or
                    System.Globalization.UnicodeCategory.EnclosingMark)
                    continue;

                count++;
            }

            return count;
        }

        public GeneNameButton(string name)
        {
            Text = name;
            // Count displayed text elements so an accented letter, including
            // a decomposed letter-plus-combining-accent, is still one character.
            _centerName = CountTextElements(name) <= 13;
            SetWidth = NameButtonWidth;
            MaxWidth = NameButtonWidth;
            ToolTip = name;

            // Keep the original button style and clip the original label
            // directly through the button's content bounds.
            RectClipContent = true;
            // Let the button's content clipping be the final boundary. The
            // Label control's own ClipText mode can measure its content as
            // empty in this dynamic layout, hiding both gene names and ???.
            Label.ClipText = false;
            Label.HorizontalAlignment = HAlignment.Left;
            Label.HorizontalExpand = false;
            Label.Measure(Vector2Helpers.Infinity);
            _textWidth = Label.DesiredSize.X;

            Label.Visible = true;
            OnResized += RefreshMetrics;

            OnMouseEntered += _ =>
            {
                _hovered = true;
                RefreshMetrics();
                ResetScroll();
                if (_overflow > 0f)
                    _pause = PauseAtEdge;
            };
            OnMouseExited += _ =>
            {
                _hovered = false;
                ResetScroll();
            };
        }

        protected override void FrameUpdate(FrameEventArgs args)
        {
            base.FrameUpdate(args);
            RefreshMetrics();

            // Long names remain aligned to the left while idle and only
            // scroll when the pointer is over this button.
            if (_centerName || !_hovered || _overflow <= 0f)
            {
                ResetScroll();
                return;
            }

            if (_pause > 0f)
            {
                _pause -= args.DeltaSeconds;
            }
            else
            {
                _scrollOffset += _direction * ScrollSpeed * args.DeltaSeconds;
                if (_scrollOffset <= -_overflow)
                {
                    _scrollOffset = -_overflow;
                    _direction = 1;
                    _pause = PauseAtEdge;
                }
                else if (_scrollOffset >= 0f)
                {
                    _scrollOffset = 0f;
                    _direction = -1;
                    _pause = PauseAtEdge;
                }
            }

            SetLabelPosition();
        }

        protected override Vector2 ArrangeOverride(Vector2 finalSize)
        {
            var arranged = base.ArrangeOverride(finalSize);

            // ContainerButton normally arranges every child to the content
            // width. That makes a long label itself as narrow as the button,
            // so centering its text centers only the clipped prefix. Give the
            // label its measured width, then let the button's clip rectangle
            // provide the visible viewport for both short and long names.
            Label.Measure(Vector2Helpers.Infinity);
            var textWidth = Label.DesiredSize.X;
            if (textWidth <= 0f)
                return arranged;

            if (Label.MinWidth < textWidth)
                Label.MinWidth = textWidth;

            // ContainerButton initially measures its label using the button's
            // narrow content width. Preserve the full measured text width so
            // long names still have a real overflow distance to animate.
            var contentBox = GetButtonContentBox();
            var viewportWidth = MathF.Max(1f, contentBox.Width - SafetyMargin * 2f);

            // ArrangeOverride is the first reliable point at which the button
            // has its final size. Initialize the metrics here so names are
            // visible immediately, instead of waiting for mouse hover to run
            // RefreshMetrics.
            if (!_metricsReady || Math.Abs(viewportWidth - _lastViewportWidth) > 0.5f)
            {
                var overflow = MathF.Max(0f, textWidth - viewportWidth);
                _labelOriginX = GetTextOrigin(contentBox.Left, viewportWidth, textWidth);
                _scrollOffset = 0f;
                _direction = -1;
                _pause = overflow > 0f ? PauseAtEdge : 0f;
            }

            _textWidth = textWidth;
            _lastViewportWidth = viewportWidth;
            _overflow = MathF.Max(0f, textWidth - viewportWidth);
            _metricsReady = true;
            var origin = _metricsReady
                ? _labelOriginX
                : GetTextOrigin(contentBox.Left, viewportWidth, textWidth);
            Label.Arrange(UIBox2.FromDimensions(
                new Vector2(origin, contentBox.Top),
                new Vector2(textWidth, contentBox.Height)));
            // Arrange() establishes the child bounds, while the layout
            // helper applies the actual position used by the renderer. Do
            // this during the initial layout as well as on hover so the name
            // is visible before the pointer enters the button.
            SetLabelPosition();
            return arranged;
        }

        private void RefreshMetrics()
        {
            Label.Measure(Vector2Helpers.Infinity);
            var textWidth = Label.DesiredSize.X;
            var contentBox = GetButtonContentBox();
            var viewportWidth = MathF.Max(1f, contentBox.Width - SafetyMargin * 2f);
            if (textWidth <= 0f || contentBox.Width <= 1f)
                return;

            var currentOverflow = MathF.Max(0f, textWidth - viewportWidth);

            if (!_metricsReady)
            {
                _labelOriginX = GetTextOrigin(contentBox.Left, viewportWidth, textWidth);
                _metricsReady = true;
            }
            else if (Math.Abs(viewportWidth - _lastViewportWidth) > 0.5f)
            {
                // Layout changes can move the label while it is idle. Reposition
                // the text and recalculate the scroll distance.
                _labelOriginX = GetTextOrigin(contentBox.Left, viewportWidth, textWidth);
                _scrollOffset = 0f;
                _direction = -1;
                _pause = _hovered && currentOverflow > 0f ? PauseAtEdge : 0f;
            }

            _textWidth = textWidth;
            _lastViewportWidth = viewportWidth;
            // The usable width excludes the safety margin at both edges. The
            // animation endpoint therefore stops before glyph bounds can reach
            // the button border.
            _overflow = MathF.Max(0f, _textWidth - viewportWidth);

            if (_overflow <= 0f)
                ResetScroll();
            else if (!_hovered)
                SetLabelPosition();
        }

        private float GetTextOrigin(float contentLeft, float viewportWidth, float textWidth)
        {
            return _centerName
                ? contentLeft + SafetyMargin + (viewportWidth - textWidth) / 2f
                : contentLeft + SafetyMargin;
        }

        private void ResetScroll()
        {
            _scrollOffset = 0f;
            _direction = -1;
            _pause = 0f;
            if (_metricsReady)
                SetLabelPosition();
        }

        private void SetLabelPosition()
        {
            LayoutContainer.SetPosition(Label, new Vector2(
                _labelOriginX + _scrollOffset,
                Label.Position.Y));
        }

        private UIBox2 GetButtonContentBox()
        {
            if (TryGetStyleProperty<StyleBox>(ContainerButton.StylePropertyStyleBox, out var style))
                return style.GetContentBox(UIBox2.FromDimensions(Vector2.Zero, Size), 1f);

            return UIBox2.FromDimensions(Vector2.Zero, Size);
        }
    }
}

