using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

namespace FYP {
[Serializable] public class Option { public string id,label; }
public class NarrativeCompanion : MonoBehaviour {
    public TMP_Text panel;
    public string url="", publishableKey="", version="1.0";
    public bool share;
    [Serializable] class Query { public string g,v,n; }
    [Serializable] class Vote { public string game,version,node,choice,session,@event; }
    [Serializable] class Token { public string access_token,refresh_token; public int expires_in; }
    [Serializable] class Refresh { public string refresh_token; }
    [Serializable] class Row { public string choice; public float pct; public long votes; }
    [Serializable] class Result { public Row[] rows; }
    readonly List<string> path=new List<string>();
    readonly Queue<Vote> pending=new Queue<Vote>();
    string session=Guid.NewGuid().ToString(), current, node, summary;
    Option[] options;
    int revision;
    bool sending;
    Token identity;
    double expires;
    bool Online => url.StartsWith("https://") && publishableKey.Length>0;

    public void ResetPath(){ path.Clear(); current=null; revision++; session=Guid.NewGuid().ToString(); }
    void OnDisable(){ StopAllCoroutines(); pending.Clear(); sending=false; ResetPath(); if(panel) panel.text=""; }
    public void NotifyStateChange(string gameId,string nodeId,Option[] choices,string hint=""){
        if(!isActiveAndEnabled)return;
        if(current!=gameId) ResetPath();
        current=gameId; node=nodeId; options=choices;
        path.Add(node); revision++;
        summary="<color=#BDFA85>YOUR PATH</color>\n"+string.Join(" / ",path)+"\n\n"+hint+"\n\n";
        if(panel) panel.text=summary+(choices.Length==0?"End":Online?"Loading...":"Data unavailable");
        if(Online && choices.Length>0) StartCoroutine(Read(revision));
    }
    UnityWebRequest Post(string route,string body){
        var r=new UnityWebRequest(url.TrimEnd('/')+route,"POST");
        r.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
        r.downloadHandler=new DownloadHandlerBuffer();
        r.SetRequestHeader("Content-Type","application/json");
        r.SetRequestHeader("apikey",publishableKey);
        r.timeout=8;
        return r;
    }
    IEnumerator Read(int ticket){
        using(var r=Post("/rest/v1/rpc/stats",JsonUtility.ToJson(new Query{g=current,v=version,n=node}))){
            yield return r.SendWebRequest();
            if(ticket!=revision || !panel)yield break;
            panel.text=summary+"Data unavailable";
            if(r.result!=UnityWebRequest.Result.Success)yield break;
            var rows=JsonUtility.FromJson<Result>(r.downloadHandler.text).rows;
            if(rows.Length!=options.Length)yield break;
            string lines=""; long total=0;
            foreach(var o in options){
                var x=Array.Find(rows,a=>a.choice==o.id);
                if(x==null)yield break;
                total+=x.votes;
                lines+=o.label+"   "+x.pct.ToString("F1")+"%\n";
            }
            panel.text=summary+(total==0?"No votes yet":total+" first choices\n"+lines);
        }
    }
    public void RecordChoice(string gameId,string nodeId,string choiceId){
        if(!isActiveAndEnabled || !share || !Online || gameId!=current || nodeId!=node ||
           !Array.Exists(options,o=>o.id==choiceId))return;
        pending.Enqueue(new Vote{game=current,version=version,node=node,choice=choiceId,
            session=session,@event=Guid.NewGuid().ToString()});
        if(!sending)StartCoroutine(Send());
    }
    IEnumerator Send(){
        sending=true;
        try {
            while(share && pending.Count>0){
                if(identity==null || Time.realtimeSinceStartupAsDouble>=expires){
                    using(var r=identity==null?Post("/auth/v1/signup","{}"):
                        Post("/auth/v1/token?grant_type=refresh_token",JsonUtility.ToJson(new Refresh{refresh_token=identity.refresh_token}))){
                        yield return r.SendWebRequest();
                        if(r.result!=UnityWebRequest.Result.Success){Debug.LogWarning("Sign-in failed");yield break;}
                        identity=JsonUtility.FromJson<Token>(r.downloadHandler.text);
                        expires=Time.realtimeSinceStartupAsDouble+identity.expires_in-30;
                    }
                }
                if(!share)yield break;
                using(var r=Post("/rest/v1/choice_events",JsonUtility.ToJson(pending.Peek()))){
                    r.SetRequestHeader("Authorization","Bearer "+identity.access_token);
                    yield return r.SendWebRequest();
                    if(r.result!=UnityWebRequest.Result.Success && r.responseCode!=409){
                        Debug.LogWarning("Upload pending until next choice");yield break;
                    }
                    pending.Dequeue();
                }
            }
        } finally {sending=false;}
    }
}
}
