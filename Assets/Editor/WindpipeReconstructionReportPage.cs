using LtAhmed.Missions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    // The recovered page, laid out like the transfer order in LARYNX LABYRINTH: cream paper, centred, on its own shot.
    static void BuildReportPage(MissionClosingSequence report,WindpipeExchange local)
    {
        // Compared by name: these names contain "/", which Transform.Find would read as a path.
        var replaced=new[]{"Recovered original / transfer evidence","ROOK / personnel archive in recovered original","Evidence / ROOK transfer page"};
        for(int i=report.overlay.transform.childCount-1;i>=0;i--){var old=report.overlay.transform.GetChild(i);if(System.Array.IndexOf(replaced,old.name)>=0)Object.DestroyImmediate(old.gameObject);}
        var ink=new Color(.12f,.13f,.14f);
        var page=new GameObject("Evidence / ROOK transfer page",typeof(RectTransform),typeof(Image));page.transform.SetParent(report.overlay.transform,false);Place(page.transform,.36f,.25f,.64f,.9f);
        var paper=page.GetComponent<Image>();paper.color=new Color(.91f,.89f,.8f,.98f);paper.raycastTarget=false;
        void Line(string name,string words,float bottom,float top){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(page.transform,false);Place(go.transform,.06f,bottom,.94f,top);var t=go.GetComponent<TMP_Text>();t.font=font;t.fontSize=30;t.color=ink;t.text=words;t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;}
        Line("Page heading","D-17 / ROUTING COPY",.87f,.97f);
        var border=new GameObject("Photograph border",typeof(RectTransform),typeof(Image));border.transform.SetParent(page.transform,false);Place(border.transform,.5f,.68f,.5f,.68f);((RectTransform)border.transform).sizeDelta=new Vector2(204,204);border.GetComponent<Image>().color=ink;border.GetComponent<Image>().raycastTarget=false;
        var photo=new GameObject("ROOK / archived photograph",typeof(RectTransform),typeof(RawImage));photo.transform.SetParent(border.transform,false);Place(photo.transform,0,0,1,1);var r=(RectTransform)photo.transform;r.offsetMin=Vector2.one*3;r.offsetMax=Vector2.one*-3;var image=photo.GetComponent<RawImage>();image.texture=local.archivedPortrait.GetComponent<RawImage>().texture;image.raycastTarget=false;
        Line("Page text","PERSONNEL: ROOK\nSTATUS: UNACCOUNTED\n\nTO: LARYNX LABYRINTH\n\nCARGO COUNT EXCLUDES\nTHE PERSONNEL TRANSFER",.04f,.48f);
        page.SetActive(false);local.reportPage=page;local.reportPageStart=7;local.reportPageEnd=15;
    }
    static void Place(Transform t,float left,float bottom,float right,float top){var r=(RectTransform)t;r.anchorMin=new Vector2(left,bottom);r.anchorMax=new Vector2(right,top);r.offsetMin=r.offsetMax=Vector2.zero;}
    // Changes the saved scene in place; nothing else in the mission is rebuilt.
    static void ApplyReportPage(){Open();var local=Object.FindFirstObjectByType<WindpipeExchange>();font=local.reportSequence.overlay.GetComponentInChildren<TMP_Text>(true).font;BuildReportPage(local.reportSequence,local);
        foreach(var name in new[]{"Recovered original / transfer evidence","ROOK / personnel archive in recovered original"})Require(!System.Linq.Enumerable.Any(All<Transform>(),t=>t.name==name),"Old report panel removed: "+name);
        UnityEditor.EditorUtility.SetDirty(local);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(local.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(local.gameObject.scene);}
}
