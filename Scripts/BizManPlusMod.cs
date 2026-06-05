#nullable enable
using System;
using System.Threading.Tasks;
using BAModAPI;
using UnityEngine;
using UnityEngine.UI;

[assembly: RegisterModClass(typeof(BizManPlusMod))]
[assembly: RegisterModClass(typeof(BizManPlusCityMod))]

[ModEntryOnInitializationLoad]
public class BizManPlusMod : IModBigAmbitions
{
    public string[] RelativeAssetBundlePaths => Array.Empty<string>();

    public Task OnLoadAsync(ModContext context)
    {
        return Task.CompletedTask;
    }

    public Task OnUnloadAsync()
    {
        return Task.CompletedTask;
    }
}

[ModEntryOnCityLoad]
public class BizManPlusCityMod : IModBigAmbitions
{

    public string[] RelativeAssetBundlePaths => Array.Empty<string>();

    public Task OnLoadAsync(ModContext context)
    {
        return Task.CompletedTask;
    }

    public Task OnUnloadAsync()
    {
        return Task.CompletedTask;
    }
}