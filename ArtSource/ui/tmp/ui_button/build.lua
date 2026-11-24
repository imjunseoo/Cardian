local spr = Sprite(48, 20, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_button/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_button/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.100
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_button/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.100
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_button/L0_F3.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "normal" end
do local t = spr:newTag(2, 2); t.name = "hover" end
do local t = spr:newTag(3, 3); t.name = "pressed" end
do local t = spr:newTag(4, 4); t.name = "disabled" end
do local s = spr:newSlice(Rectangle(0,0,48,20)); s.name = "button"
  s.center = Rectangle(4,4,40,10)
end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_button.aseprite")
spr:close()
