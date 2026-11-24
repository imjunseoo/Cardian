local spr = Sprite(32, 32, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "fx"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.050
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_wave/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.050
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_wave/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.050
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_wave/L0_F2.png" }, Point(0,0))
do local t = spr:newTag(1, 3); t.name = "fly" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/FX/fx_arcane_wave.aseprite")
spr:close()
