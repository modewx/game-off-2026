using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Cutscene : MonoBehaviour
{
    public enum StartsWhen { SceneStarts, PlayerReaches, PlayerCanListen }

    [SerializeField] StartsWhen startsWhen;
    [SerializeField] Conversation conversation;
    [SerializeField] List<NpcSchedule> actors = new();
    [SerializeField] ConversationRunner runner;
    [SerializeField] float radius = 1.5f;

    private bool played;

    void Update()
    {
        if (played || CharacterTime.World != TimeState.Running || !Ready()) return;
        played = true;
        StartCoroutine(Run());
    }

    private bool Ready() => startsWhen switch
    {
        StartsWhen.PlayerReaches => Vector3.Distance(runner.transform.position, transform.position) <= radius,
        StartsWhen.PlayerCanListen => runner.CanListen(),
        _ => true
    };

    private IEnumerator Run()
    {
        CharacterTime.SetState(TimeState.Paused);
        yield return runner.Play(conversation, actors);
        CharacterTime.SetState(TimeState.Running);
    }
}
