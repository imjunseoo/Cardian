local spr = Sprite(12, 10, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_target/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_target/L0_F1.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "target" end
do local t = spr:newTag(2, 2); t.name = "hover" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_target.aseprite")
spr:close()
