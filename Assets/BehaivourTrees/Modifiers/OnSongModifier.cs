using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "On Song", story: "On hearing [Song]", category: "Rules", id: "afa4467a4dc14e3a8de679bc720f1293")]
public partial class OnSongModifier : PassThroughModifier
{
    [SerializeReference] public BlackboardVariable<Song> Song;

    protected override Status OnStart()
    {
        if (Song.ValueOrDefault() != null) return base.OnStart();
        LogFailure("On Song needs a Song.", isError: true);
        return Status.Failure;
    }
}
