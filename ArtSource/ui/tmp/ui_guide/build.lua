local spr = Sprite(16, 16, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.100
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.100
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F3.png" }, Point(0,0))
spr.frames[5].duration = 0.100
spr:newCel(layers[1], 5, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F4.png" }, Point(0,0))
spr.frames[6].duration = 0.100
spr:newCel(layers[1], 6, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F5.png" }, Point(0,0))
spr.frames[7].duration = 0.100
spr:newCel(layers[1], 7, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F6.png" }, Point(0,0))
spr.frames[8].duration = 0.100
spr:newCel(layers[1], 8, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F7.png" }, Point(0,0))
spr.frames[9].duration = 0.100
spr:newCel(layers[1], 9, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_guide/L0_F8.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "target" end
do local t = spr:newTag(2, 2); t.name = "edge_n" end
do local t = spr:newTag(3, 3); t.name = "edge_ne" end
do local t = spr:newTag(4, 4); t.name = "edge_e" end
do local t = spr:newTag(5, 5); t.name = "edge_se" end
do local t = spr:newTag(6, 6); t.name = "edge_s" end
do local t = spr:newTag(7, 7); t.name = "edge_sw" end
do local t = spr:newTag(8, 8); t.name = "edge_w" end
do local t = spr:newTag(9, 9); t.name = "edge_nw" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_guide.aseprite")
spr:close()
