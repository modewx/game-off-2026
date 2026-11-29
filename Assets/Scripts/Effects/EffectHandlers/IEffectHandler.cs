using System;
using System.Collections.Generic;
using System.Text;

public interface IEffectHandler
{
    void Start(EffectData effectData);
    void ExitEffectArea();
    void Update(EffectTimer timer);
    void End();
}
