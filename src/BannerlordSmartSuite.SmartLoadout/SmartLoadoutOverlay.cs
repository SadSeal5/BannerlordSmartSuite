using System;
using BannerlordSmartSuite.Core.Localization;
using BannerlordSmartSuite.Core.Logging;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.ScreenSystem;

namespace BannerlordSmartSuite.SmartLoadout
{
    /// <summary>
    /// Attaches a programmatic Gauntlet button directly to the active Inventory screen
    /// without overriding vanilla XML prefabs or requiring UIExtenderEx.
    /// </summary>
    internal sealed class SmartLoadoutOverlay
    {
        private ScreenBase _attachedScreen;
        private GauntletLayer _layer;
        private ButtonWidget _button;
        private TextWidget _label;
        private string _lastLabelText;

        public bool IsAttached => _layer != null && _attachedScreen != null;

        public void EnsureAttached(ScreenBase screen, SPInventoryVM vm)
        {
            if (screen == null)
            {
                Detach();
                return;
            }

            if (_attachedScreen != screen)
            {
                Detach();
                Attach(screen);
            }

            UpdateLabel(vm);
        }

        private void Attach(ScreenBase screen)
        {
            try
            {
                var layer = new GauntletLayer("SmartLoadoutInventoryOverlay", 150, shouldClear: false);
                UIContext context = layer.UIContext;
                if (context == null || context.Root == null)
                {
                    return;
                }

                var button = new ButtonWidget(context)
                {
                    WidthSizePolicy = SizePolicy.Fixed,
                    HeightSizePolicy = SizePolicy.Fixed,
                    SuggestedWidth = 220f,
                    SuggestedHeight = 36f,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Top,
                    MarginTop = 76f,
                    IsVisible = true,
                    IsEnabled = true
                };

                Brush buttonBrush = context.GetBrush("ButtonBrush2")
                    ?? context.GetBrush("Popup.Done.Button")
                    ?? context.BrushFactory?.DefaultBrush;
                if (buttonBrush != null)
                {
                    button.Brush = buttonBrush;
                }

                var label = new TextWidget(context)
                {
                    WidthSizePolicy = SizePolicy.StretchToParent,
                    HeightSizePolicy = SizePolicy.StretchToParent,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsEnabled = false
                };

                Brush textBrush = context.GetBrush("Popup.Button.Text")
                    ?? context.GetBrush("Inventory.Character.Name.Text")
                    ?? context.BrushFactory?.DefaultBrush;
                if (textBrush != null)
                {
                    label.Brush = textBrush;
                }

                button.AddChild(label);
                button.ClickEventHandlers.Add(OnButtonClicked);

                context.Root.AddChild(button);
                layer.InputRestrictions.SetInputRestrictions(isMouseVisible: true, mask: TaleWorlds.Library.InputUsageMask.MouseButtons);
                screen.AddLayer(layer);

                _attachedScreen = screen;
                _layer = layer;
                _button = button;
                _label = label;
                _lastLabelText = null;
            }
            catch (Exception ex)
            {
                SuiteLogger.Error("[SmartLoadout] Failed to attach Inventory overlay button:", ex);
                Detach();
            }
        }

        private void OnButtonClicked(Widget widget)
        {
            SPInventoryVM vm = SPInventoryVMPatch.ActiveVM;
            if (vm != null)
            {
                SmartLoadoutApplier.ApplyToCurrentInventoryCharacter(vm);
                UpdateLabel(vm);
            }
        }

        private void UpdateLabel(SPInventoryVM vm)
        {
            if (_label == null)
                return;

            bool tr = SuiteLocalization.IsTurkish();
            LoadoutRole role = SmartLoadoutApplier.GetActiveHeroRole(vm);
            string roleText = LoadoutOptimizer.GetRoleLabel(role, tr);
            string text = tr ? $"Akıllı Ekipman: {roleText}" : $"Smart Loadout: {roleText}";

            if (!string.Equals(_lastLabelText, text, StringComparison.Ordinal))
            {
                _label.Text = text;
                _lastLabelText = text;
            }
        }

        public void Detach()
        {
            try
            {
                if (_button != null)
                {
                    _button.ClickEventHandlers.Remove(OnButtonClicked);
                }

                if (_attachedScreen != null && _layer != null)
                {
                    _attachedScreen.RemoveLayer(_layer);
                }
            }
            catch
            {
                // Ignore cleanup errors when screen is already tearing down.
            }
            finally
            {
                _attachedScreen = null;
                _layer = null;
                _button = null;
                _label = null;
                _lastLabelText = null;
            }
        }
    }
}
