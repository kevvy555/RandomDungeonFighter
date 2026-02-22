@echo off
REM Generate ForgeAtlas using Nez SpriteAtlasPacker
cd /d "C:\Users\Kevin\source\repos\RandomDungeonFighter2\Nez-master\Nez.SpriteAtlasPacker\PrebuiltExecutable"

set SOURCE=C:\Users\Kevin\OneDrive\Documents\Gaming\RandomDungeonFighter\Assets\Textures\UI\ForgeImages
set OUTPUT=C:\Users\Kevin\source\repos\RandomDungeonFighter2\RandomDungeonFighter.GraphicsEngine\Content\Images\UI

REM Run the sprite atlas packer with correct syntax
REM Format: SpriteAtlasPacker.exe -image:out.png -map:out.atlas -pad:6 -originX:0.5 -originY:0.5 input_folder
SpriteAtlasPacker.exe -image:ForgeAtlas.png -map:ForgeAtlas.atlas -pad:6 -originX:0.5 -originY:0.5 "%SOURCE%"

REM Copy output files to content folder
if exist ForgeAtlas.png (
    copy /Y ForgeAtlas.png "%OUTPUT%\ForgeAtlas.png"
    copy /Y ForgeAtlas.atlas "%OUTPUT%\ForgeAtlas.atlas"
    echo.
    echo Atlas generated successfully!
    dir "%OUTPUT%\ForgeAtlas.*"
) else (
    echo Failed to generate atlas
    exit /b 1
)

pause
