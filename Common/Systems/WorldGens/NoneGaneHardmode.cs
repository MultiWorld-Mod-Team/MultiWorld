using System.Collections.Generic;
using Terraria.WorldBuilding;
namespace MultiWorld.Common.Systems.WorldGens
{
    public class NoneGaneHardmode
    {
        public static List<string> removeList = [
            "Hardmode Good Remix",
            "Hardmode Good",
            "Hardmode Evil",
            "Hardmode Walls",
        ];

        /// <summary>
        /// Disables evil and hallow conversion passes for maps that should not receive a hardmode biome.
        /// </summary>
        /// <param name="tasks">The hardmode generation passes to filter.</param>
        public static List<GenPass> Gens(List<GenPass> tasks)
        {
            foreach (string item in removeList)
            {
                int index = tasks.FindIndex(genpass => genpass.Name.Equals(item));
                if (index != -1)
                {
                    tasks[index].Disable();
                }
            }
            return tasks;
        }
    }
}
