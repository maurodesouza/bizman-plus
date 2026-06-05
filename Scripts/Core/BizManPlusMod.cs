#nullable enable
using System.Threading.Tasks;
using BAModAPI;
using UI;
using UI.Smartphone;
using Extensions;

[assembly: RegisterModClass(typeof(BizManPlus.Core.BizManPlusMod))]
[assembly: RegisterModClass(typeof(BizManPlus.Core.BizManPlusCityMod))]

namespace BizManPlus.Core
{
    [ModEntryOnInitializationLoad]
    public class BizManPlusMod : IModBigAmbitions
    {
        private ModContext? _context;

        public string[] RelativeAssetBundlePaths => System.Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            _context = context;
            ModEvents.onModsLoaded += OnModsLoaded;
            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            ModEvents.onModsLoaded -= OnModsLoaded;
            UI.Button.FullMenuButton.Destroy();
            UI.Panel.BizManPlusPanelManager.Destroy();
            return Task.CompletedTask;
        }

        private void OnModsLoaded()
        {
            var fullMenu = InstanceBehavior<UIs>.Instance?.fullMenu;
            if (fullMenu == null)
            {
                _context?.Logger.Error("[BizMan+] Failed to find FullMenu");
                return;
            }

            // Create the button
            UI.Button.FullMenuButton.Create(
                msg => _context?.Logger.Info(msg),
                () => OnButtonClicked(fullMenu)
            );

            // Create the panel
            UI.Panel.BizManPlusPanelManager.Create(
                fullMenu,
                msg => _context?.Logger.Info(msg)
            );
        }

        private void OnButtonClicked(FullMenu fullMenu)
        {
            UI.Panel.BizManPlusPanelManager.Show(
                fullMenu,
                msg => _context?.Logger.Info(msg)
            );
        }
    }

    [ModEntryOnCityLoad]
    public class BizManPlusCityMod : IModBigAmbitions
    {
        public string[] RelativeAssetBundlePaths => System.Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            return Task.CompletedTask;
        }
    }
}
