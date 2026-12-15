using TMPro;
using UnityEngine;
namespace LtAhmed.Missions
{
    public sealed class EnvironmentalIntel : MonoBehaviour
    {
        public MissionFlowController flow;
        public TMP_Text label;
        public Canvas canvas;
        bool memoShown, fileShown;
        float until;
        void OnEnable(){if(flow!=null)flow.Changed+=Refresh;}
        void OnDisable(){if(flow!=null)flow.Changed-=Refresh;}
        void Refresh()
        {
            if(flow.State("classified-file")==ObjectiveState.Satisfied && !fileShown){fileShown=true;Show("CLASSIFIED / GENESIS\nOperative missing. Last contact: Genesis station.\nAhmed: He was still reporting after the clearance order.");}
            else if(flow.State("d17-memo")==ObjectiveState.Satisfied && !memoShown){memoShown=true;Show("D-17 / INTERNAL MEMO\nTransfer the archive before the inspection.\nRetain the original clearance stamp. — Records Office");}
        }
        void Show(string text){label.text=text;canvas.gameObject.SetActive(true);until=Time.time+10;}
        void Update(){if(canvas!=null && canvas.gameObject.activeSelf && (Time.time>=until || flow.manager.MissionEnded))canvas.gameObject.SetActive(false);}
    }
}
