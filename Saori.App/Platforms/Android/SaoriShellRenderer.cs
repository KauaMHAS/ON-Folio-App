
using Android.Content;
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
