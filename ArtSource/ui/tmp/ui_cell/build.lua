local spr = Sprite(24, 24, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_cell/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_cell/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.100
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_cell/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.100
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_cell/L0_F3.png" }, Point(0,0))
spr.frames[5].duration = 0.100
spr:newCel(layers[1], 5, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_cell/L0_F4.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "normal" end
do local t = spr:newTag(2, 2); t.name = "hover" end
do local t = spr:newTag(3, 3); t.name = "select" end
do local t = spr:newTag(4, 4); t.name = "empty" end
do local t = spr:newTag(5, 5); t.name = "fixed" end
do local s = spr:newSlice(Rectangle(0,0,24,24)); s.name = "cell"
  s.center = Rectangle(4,4,16,16)
end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_cell.aseprite")
spr:close()
