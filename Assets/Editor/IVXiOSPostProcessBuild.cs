#if UNITY_EDITOR && UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public static class IVXiOSPostProcessBuild
{
    [PostProcessBuild(999)]
    public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.iOS) return;

        string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
        PBXProject project = new PBXProject();
        project.ReadFromFile(projectPath);

        string mainTarget = project.GetUnityMainTargetGuid();
        string frameworkTarget = project.GetUnityFrameworkTargetGuid();

        // 1. Link required Apple system frameworks into UnityFramework
        project.AddFrameworkToProject(frameworkTarget, "Security.framework", false);
        project.AddFrameworkToProject(frameworkTarget, "SystemConfiguration.framework", false);
        project.WriteToFile(projectPath);

        // 2. Configure App Transport Security (ATS) in Info.plist
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        PlistElementDict rootDict = plist.root;
        PlistElementDict atsDict = rootDict.values.ContainsKey("NSAppTransportSecurity")
            ? rootDict["NSAppTransportSecurity"].AsDict()
            : rootDict.CreateDict("NSAppTransportSecurity");

        atsDict.SetBoolean("NSAllowsLocalNetworking", true);

        PlistElementDict exceptionDomains = atsDict.values.ContainsKey("NSExceptionDomains")
            ? atsDict["NSExceptionDomains"].AsDict()
            : atsDict.CreateDict("NSExceptionDomains");

        // Whitelist remote staging server: sdk.intelli-verse-x.ai
        PlistElementDict stagingDict = exceptionDomains.CreateDict("sdk.intelli-verse-x.ai");
        stagingDict.SetBoolean("NSExceptionAllowsInsecureHTTPLoads", true);
        stagingDict.SetBoolean("NSIncludesSubdomains", true);

        // Whitelist localhost for iOS Simulator
        PlistElementDict localhostDict = exceptionDomains.CreateDict("localhost");
        localhostDict.SetBoolean("NSExceptionAllowsInsecureHTTPLoads", true);

        plist.WriteToFile(plistPath);
    }
}
#endif
