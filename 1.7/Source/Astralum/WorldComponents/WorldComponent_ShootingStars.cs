using Astralum.Astronomy.ShootingStars;
using Astralum.Debugging;
using Astralum.DefOfs;
using Astralum.Settings;
using RimWorld.Planet;

namespace Astralum.WorldComponents
{
  public class WorldComponent_ShootingStars : WorldComponent
  {
    private readonly ModExt_ShootingStars _ext;

    public WorldComponent_ShootingStars(World world) : base(world)
    {
      _ext = InternalDefOf.Astra_ShootingStars?.GetModExtension<ModExt_ShootingStars>();

      if (_ext != null) 
        return;
      
      AstraLog.Warning("Astra_ShootingStars is missing ModExt_ShootingStars. Using fallback values.");

      _ext = new ModExt_ShootingStars();
    }

    public override void WorldComponentTick()
    {
      if (!AstraSettings.RenderShootingStars)
      {
        if (ShootingStarManager.ActiveStars.Count > 0)
          ShootingStarManager.Clear();

        return;
      }

      ShootingStarManager.Tick(_ext);
    }
  }
}