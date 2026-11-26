using UnityEngine;

[CreateAssetMenu(menuName = "Characters/State Animation Set")]
public class StateAnimationSet : ScriptableObject
{
    [SerializeField] StateAnimation[] animations = new StateAnimation[0];
    [SerializeField] StateReaction[] reactions = new StateReaction[0];

    public StateAnimation Find(InternalStateData state)
    {
        foreach (StateAnimation animation in animations)
            if (animation != null && animation.when.Matches(state)) return animation;
        return null;
    }

    public StateReaction FindReaction(InternalStateData state)
    {
        foreach (StateReaction reaction in reactions)
            if (reaction != null && reaction.when.Matches(state)) return reaction;
        return null;
    }
}
