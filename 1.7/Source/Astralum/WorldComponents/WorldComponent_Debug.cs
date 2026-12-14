using System;
using System.IO;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Generation;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Persistence;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;
using LudeonTK;
using RimWorld.Planet;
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