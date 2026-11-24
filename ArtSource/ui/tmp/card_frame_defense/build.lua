local spr = Sprite(72, 96, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/card_frame_defense/L0_F0.png" }, Point(0,0))
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/card_frame_defense.aseprite")
spr:close()
