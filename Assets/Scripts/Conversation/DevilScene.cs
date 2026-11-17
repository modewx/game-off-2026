using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DevilScene : MonoBehaviour
{
    [SerializeField] Conversation conversation;
    [SerializeField] List<NpcSchedule> actors;
    [SerializeField] Transform trigger;
    [SerializeField] ConversationRunner runner;
    [SerializeField] float radius = 1.5f;

    private bool played;

    void Update()
    {
        if (played || CharacterTime.World != TimeState.Running) return;
        if (Vector3.Distance(trigger.position, transform.position) > radius) return;
        played = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var hidden = actors.FindAll(actor => !actor.gameObject.activeSelf);

        CharacterTime.SetState(TimeState.Paused);
        yield return runner.Play(conversation, actors, (speaker, line) =>
        {
            if (line.type != BubbleType.Devil) return;
            speaker.gameObject.SetActive(true);
            CharacterTime.SetState(TimeState.Frozen, speaker.GetComponent<CharacterTime>());
        });

        foreach (var actor in hidden) actor.gameObject.SetActive(false);
        CharacterTime.SetState(TimeState.Running);
    }
}