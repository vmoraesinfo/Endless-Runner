using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// Impede gerar um .aab com a chave errada (o Play Console rejeita: "signed with the wrong key") ou com
/// os cadastros do Firebase/AdMob do app antigo. Vale também para File > Build pelo editor;
/// o caminho normal do .aab de loja é Tools/build-release.ps1.
/// APKs de teste continuam liberados.
/// </summary>
public class ReleaseSigningGuard : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android || !EditorUserBuildSettings.buildAppBundle) return;
        if (!AndroidBuild.ServicesReady())
            throw new BuildFailedException("O .aab não foi gerado: Firebase e/ou AdMob ainda são do app antigo (detalhes nas mensagens BLOQUEADO acima).");
        if (PlayerSettings.Android.useCustomKeystore && PlayerSettings.Android.keystoreName.EndsWith(AndroidBuild.Keystore)
            && PlayerSettings.Android.keyaliasName == AndroidBuild.KeyAlias && !string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)) return;
        throw new BuildFailedException(
            "O .aab da Play Store precisa ser assinado com a user.keystore do projeto (alias endless-runner). " +
            "Feche o Unity e rode no PowerShell:  & .\\Tools\\build-release.ps1 -VersionCode N");
    }
}
