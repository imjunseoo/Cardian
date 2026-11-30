local spr = Sprite(64, 64, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "fx"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.070
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_chain_whirl/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.070
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_chain_whirl/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.070
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_chain_whirl/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.070
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_chain_whirl/L0_F3.png" }, Point(0,0))
do local t = spr:newTag(1, 4); t.name = "loop" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/FX/fx_chain_whirl.aseprite")
spr:close()
