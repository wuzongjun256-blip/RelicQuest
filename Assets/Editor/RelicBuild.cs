using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RelicBuild
{
    const string PathToScene="Assets/Scenes/RelicQuest.unity";
    public static void Prepare(){
        EditorSettings.defaultBehaviorMode=EditorBehaviorMode.Mode2D;
        foreach(var id in new[]{"Hall","Court","LinChe","Sanctuary"}){
            string path="Assets/Resources/Art/"+id+".png";
            var tex=(TextureImporter)AssetImporter.GetAtPath(path);
            if(tex==null)throw new Exception("Missing texture: "+path);
            bool mipmaps=id=="LinChe";
            if(tex.npotScale==TextureImporterNPOTScale.None && tex.mipmapEnabled==mipmaps && tex.textureCompression==TextureImporterCompression.Uncompressed) continue;
            tex.textureType=TextureImporterType.Default;
            tex.npotScale=TextureImporterNPOTScale.None;
            tex.maxTextureSize=4096;
            tex.mipmapEnabled=mipmaps;
            tex.filterMode=mipmaps?FilterMode.Trilinear:FilterMode.Bilinear;
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.alphaIsTransparency=id=="LinChe";
            tex.textureCompression=TextureImporterCompression.Uncompressed;
            tex.SaveAndReimport();
        }
        PlayerSettings.companyName="LinCheStudio";
        PlayerSettings.productName="遗迹寻宝 五关版";
        PlayerSettings.bundleVersion="1.2";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        if(!File.Exists(PathToScene)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Relic Quest",typeof(Camera),typeof(AudioListener),typeof(RelicSound),typeof(RelicGame));
            camera.tag="MainCamera";
            var cam=camera.GetComponent<Camera>();
            cam.orthographic=true;
            cam.transform.position=new Vector3(0,0,-10);
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.03f,.1f,.08f);
            if(!EditorSceneManager.SaveScene(scene,PathToScene)) throw new IOException("Unable to save scene");
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(PathToScene,true)};
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Relic Quest/Build Windows x64")]
    public static void Build(){
        Prepare();
        string directory=Environment.GetEnvironmentVariable("RELIC_OUTPUT");
        if(string.IsNullOrEmpty(directory))directory=Path.GetFullPath("Build/Windows");
        Directory.CreateDirectory(directory);
        var report=BuildPipeline.BuildPlayer(new[]{PathToScene},Path.Combine(directory,"RelicQuest_v1_2.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("RELIC_BUILD: "+report.summary.result+" | errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings+" bytes="+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Windows build failed.");
    }
}
