local spr = Sprite(64, 48, ColorMode.RGB)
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
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr:newEmptyFrame()
spr.frames[1].duration = 0.040
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F0.png" }, Point(0,0))
spr.frames[2].duration = 0.040
spr:newCel(layers[1], 2, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F1.png" }, Point(0,0))
spr.frames[3].duration = 0.040
spr:newCel(layers[1], 3, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F2.png" }, Point(0,0))
spr.frames[4].duration = 0.040
spr:newCel(layers[1], 4, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F3.png" }, Point(0,0))
spr.frames[5].duration = 0.040
spr:newCel(layers[1], 5, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F4.png" }, Point(0,0))
spr.frames[6].duration = 0.040
spr:newCel(layers[1], 6, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F5.png" }, Point(0,0))
spr.frames[7].duration = 0.070
spr:newCel(layers[1], 7, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F6.png" }, Point(0,0))
spr.frames[8].duration = 0.070
spr:newCel(layers[1], 8, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F7.png" }, Point(0,0))
spr.frames[9].duration = 0.070
spr:newCel(layers[1], 9, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F8.png" }, Point(0,0))
spr.frames[10].duration = 0.070
spr:newCel(layers[1], 10, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F9.png" }, Point(0,0))
spr.frames[11].duration = 0.070
spr:newCel(layers[1], 11, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F10.png" }, Point(0,0))
spr.frames[12].duration = 0.070
spr:newCel(layers[1], 12, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F11.png" }, Point(0,0))
spr.frames[13].duration = 0.070
spr:newCel(layers[1], 13, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F12.png" }, Point(0,0))
spr.frames[14].duration = 0.070
spr:newCel(layers[1], 14, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/fx/tmp/fx_boss_bite/L0_F13.png" }, Point(0,0))
do local t = spr:newTag(1, 6); t.name = "play" end
do local t = spr:newTag(7, 14); t.name = "intro" end
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/FX/fx_boss_bite.aseprite")
spr:close()
