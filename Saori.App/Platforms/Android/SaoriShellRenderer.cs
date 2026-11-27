
using Android.Content;
using Google.Android.Material.BottomNavigation;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.Controls.Platform.Compatibility;

namespace Saori.App.Platforms.Android
{
    public class SaoriShellRenderer : ShellRenderer
    {
        public SaoriShellRenderer(Context context)
            : base(context)
        {
        }

        protected override IShellItemRenderer CreateShellItemRenderer(
            ShellItem shellItem)
        {
            return new SaoriShellItemRenderer(this);
        }

        protected override IShellBottomNavViewAppearanceTracker CreateBottomNavViewAppearanceTracker(
            ShellItem shellItem)
        {
            return new SaoriBottomNavViewAppearanceTracker(this, shellItem);
        }
    }

    public class SaoriBottomNavViewAppearanceTracker : ShellBottomNavViewAppearanceTracker
    {
        public SaoriBottomNavViewAppearanceTracker(
            IShellContext context,
            ShellItem shellItem)
            : base(context, shellItem)
        {
        }

        public override void SetAppearance(
            BottomNavigationView bottomView,
            IShellAppearanceElement appearance)
        {
            base.SetAppearance(bottomView, appearance);

            bottomView.ItemBackground = null;
        }
    }

    public class SaoriShellItemRenderer : ShellItemRenderer
    {
        private bool _voltando;

        public SaoriShellItemRenderer(IShellContext context)
            : base(context)
        {
        }

        protected override async void OnTabReselected(
            ShellSection aba)
        {
            base.OnTabReselected(aba);

            if (_voltando ||
                aba.Navigation.NavigationStack.Count <= 1)
            {
                return;
            }

            _voltando = true;

            try
            {
                await aba.Navigation.PopToRootAsync(false);
            }
            finally
            {
                _voltando = false;
            }
        }
    }
}
