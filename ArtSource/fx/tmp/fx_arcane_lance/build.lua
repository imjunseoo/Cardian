local spr = Sprite(72, 24, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "fx"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.050
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.050
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.050
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.055
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F3.png" }, Point(0,0))
spr.frames[5].duration = 0.055
spr:newCel(layers[1], 5, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F4.png" }, Point(0,0))
spr.frames[6].duration = 0.055
spr:newCel(layers[1], 6, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F5.png" }, Point(0,0))
spr.frames[7].duration = 0.055
spr:newCel(layers[1], 7, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F6.png" }, Point(0,0))
spr.frames[8].duration = 0.055
spr:newCel(layers[1], 8, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_arcane_lance/L0_F7.png" }, Point(0,0))
do local t = spr:newTag(1, 3); t.name = "fly" end
do local t = spr:newTag(4, 8); t.name = "pierce" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/FX/fx_arcane_lance.aseprite")
spr:close()
