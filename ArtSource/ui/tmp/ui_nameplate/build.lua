local spr = Sprite(24, 18, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "main"
spr:newEmptyFrame()
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_nameplate/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.100
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_nameplate/L0_F1.png" }, Point(0,0))
do local t = spr:newTag(1, 1); t.name = "npc" end
do local t = spr:newTag(2, 2); t.name = "riet" end
do local s = spr:newSlice(Rectangle(0,0,24,18)); s.name = "plate"
  s.center = Rectangle(4,4,16,10)
end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_nameplate.aseprite")
spr:close()
