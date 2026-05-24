using Microsoft.Xna.Framework;
using Nez;

namespace RandomDungeonFighter.GraphicsEngine
{
    /// <summary>
    /// A simple empty scene demonstrating Nez integration.
    /// This scene clears the screen to a dark gray color.
    /// </summary>
    public class EmptyScene : Scene
    {
        public override void Initialize()
        {
            base.Initialize();

            // Set the background color
            ClearColor = EmptyScenePolicy.BackgroundColor;

            // Add a default renderer
            AddRenderer(new DefaultRenderer());
            
            // Log successful initialization
            System.Diagnostics.Debug.WriteLine("EmptyScene initialized successfully with DirectX backend");
        }

        public override void Update()
        {
            base.Update();
            
            // Future: Add update logic here
        }
    }
}
