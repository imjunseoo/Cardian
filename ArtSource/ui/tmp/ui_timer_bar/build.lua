local spr = Sprite(16, 10, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_timer_bar/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_timer_bar/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.100
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_timer_bar/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.100
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_timer_bar/L0_F3.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "frame" end
do local t = spr:newTag(2, 2); t.name = "fill" end
do local t = spr:newTag(3, 3); t.name = "fill_warn" end
do local t = spr:newTag(4, 4); t.name = "fill_danger" end
do local s = spr:newSlice(Rectangle(0,0,16,10)); s.name = "bar"
  s.center = Rectangle(2,2,12,6)
end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_timer_bar.aseprite")
spr:close()
