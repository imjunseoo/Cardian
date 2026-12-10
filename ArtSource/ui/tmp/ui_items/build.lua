local spr = Sprite(32, 32, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "blank_card"
do local l = spr:newLayer(); l.name = "dowin_bullet"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "torben_box"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "dew_mushroom"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "blank_card_big"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "salve"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "vine_stone"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "dried_mushroom"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "dew_soup"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "lunchbox"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "whetstone"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "tinder"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "return_stone"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "return_stone_cracked"; layers[#layers+1] = l end
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L0_F0.png" }, Point(0,0))
spr:newCel(layers[2], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L1_F0.png" }, Point(0,0))
spr:newCel(layers[3], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L2_F0.png" }, Point(0,0))
spr:newCel(layers[4], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L3_F0.png" }, Point(0,0))
spr:newCel(layers[5], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L4_F0.png" }, Point(0,0))
spr:newCel(layers[6], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L5_F0.png" }, Point(0,0))
spr:newCel(layers[7], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L6_F0.png" }, Point(0,0))
spr:newCel(layers[8], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L7_F0.png" }, Point(0,0))
spr:newCel(layers[9], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L8_F0.png" }, Point(0,0))
spr:newCel(layers[10], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L9_F0.png" }, Point(0,0))
spr:newCel(layers[11], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L10_F0.png" }, Point(0,0))
spr:newCel(layers[12], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L11_F0.png" }, Point(0,0))
spr:newCel(layers[13], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L12_F0.png" }, Point(0,0))
spr:newCel(layers[14], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_items/L13_F0.png" }, Point(0,0))
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_items.aseprite")
spr:close()
