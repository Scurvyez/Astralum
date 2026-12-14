using System;
using Astralum.API;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;
using LudeonTK;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.WorldComponents
{
  public class WorldComponent_Debug : WorldComponent
  {
    public WorldComponent_Debug(World world) : base(world)
    {
    }

  }
}