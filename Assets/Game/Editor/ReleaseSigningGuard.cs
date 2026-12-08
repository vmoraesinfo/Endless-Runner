using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// Impede gerar um .aab assinado com a chave de debug (o Play Console rejeita: "signed with the wrong key").
/// Isso acontece ao usar File > Build pelo editor; o .aab de loja deve sair de Tools/build-release.ps1.
/// APKs de teste continuam liberados.
/// </summary>
public class ReleaseSigningGuard : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android || !EditorUserBuildSettings.buildAppBundle) return;
        if (PlayerSettings.Android.useCustomKeystore && !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)) return;
        throw new BuildFailedException(
            "O .aab da Play Store precisa ser assinado com C:/projects/trafficrush.keystore. " +
            "Feche o Unity e rode no PowerShell:  & .\\Tools\\build-release.ps1 -VersionCode N");
    }
}
