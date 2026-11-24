local spr = Sprite(80, 104, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_card_hl/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_card_hl/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.100
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_card_hl/L0_F2.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "hover" end
do local t = spr:newTag(2, 2); t.name = "select" end
do local t = spr:newTag(3, 3); t.name = "invalid" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_card_hl.aseprite")
spr:close()
