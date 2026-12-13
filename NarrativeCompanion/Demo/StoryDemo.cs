using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using FYP;

public class StoryDemo : MonoBehaviour {
    [Serializable] public class Edge : Option { public int next; }
    [Serializable] public class Node { public string id,line,hint; public int seconds; public Edge[] choices; }
    [Serializable] public class Story { public string id,title; public Node[] nodes; }

    // Adapter: romance uses a dialogue state machine independent of edge.next.
    int Resolve(int index){
        if(game.id!="romance")return scene.choices[index].next;
        return scene.id=="N01"?1+index:3+index;
    }
    public NarrativeCompanion companion;
    Story game;
    Node scene;
    float deadline;
    bool assist=true, consent;
    bool Active => assist && companion && companion.isActiveAndEnabled;
    void Start(){
        if(!companion)companion=GetComponent<NarrativeCompanion>();
        if(!companion || companion.panel)return;
        var canvas=new GameObject("Overlay",typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var txt=new GameObject("Hints",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        txt.transform.SetParent(canvas.transform,false);
        txt.rectTransform.anchorMin=new Vector2(.63f,.12f);
        txt.rectTransform.anchorMax=new Vector2(.94f,.8f);
        txt.rectTransform.offsetMin=txt.rectTransform.offsetMax=Vector2.zero;
        txt.enableAutoSizing=true; txt.fontSizeMin=11; txt.fontSizeMax=28;
        companion.panel=txt;
    }
    void Enter(int index){
        scene=game.nodes[index];
        deadline=Time.unscaledTime+scene.seconds;
        if(Active)companion.NotifyStateChange(game.id,scene.id,scene.choices,scene.hint);
    }
    void Update(){
        if(game!=null && scene.seconds>0 && Time.unscaledTime>=deadline)Enter(9);
    }
    void OnGUI(){
        GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1100f,Screen.height/620f,1));
        // Camera background leaves the overlay canvas visible.
        if(Camera.main){Camera.main.clearFlags=CameraClearFlags.SolidColor;Camera.main.backgroundColor=new Color(.06f,.1f,.14f);}
        GUI.skin.label.fontSize=24; GUI.skin.button.fontSize=20; GUI.skin.toggle.fontSize=18;
        GUI.contentColor=Color.white;
        GUI.Label(new Rect(60,45,900,48),"NARRATIVE COMPANION    /    "+(game==null?"Story library":game.title+"    "+scene.id));
        if(game==null){
            assist=GUI.Toggle(new Rect(60,130,800,42),assist,"  Enable companion");
            consent=GUI.Toggle(new Rect(60,180,990,48),consent,"  Share choices, story version, node and anonymous player/session IDs with this study");
            int y=260;
            foreach(string id in new[]{"detective","romance","adventure"}){
                if(GUI.Button(new Rect(60,y,550,58),id.ToUpperInvariant())){
                    game=JsonUtility.FromJson<Story>(Resources.Load<TextAsset>(id).text);
                    if(companion){companion.share=consent && assist;companion.ResetPath();}
                    Enter(0);return;
                }
                y+=74;
            }
            return;
        }
        GUI.Label(new Rect(60,126,550,115),scene.line);
        if(scene.seconds>0)GUI.Label(new Rect(60,220,550,45),Mathf.CeilToInt(deadline-Time.unscaledTime)+" s");
        for(int i=0;i<scene.choices.Length;i++){
            if(GUI.Button(new Rect(60,275+i*70,550,56),scene.choices[i].label)){
                int next=Resolve(i);
                try{if(Active)companion.RecordChoice(game.id,scene.id,scene.choices[i].id);}
                finally{Enter(next);}
                return;
            }
        }
        if(GUI.Button(new Rect(60,525,220,48),"Story library")){
            game=null;
            if(companion){companion.ResetPath();if(companion.panel)companion.panel.text="";}
        }
    }
}
