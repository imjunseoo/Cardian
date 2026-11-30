local spr = Sprite(32, 32, ColorMode.RGB)
spr:setPalette(Palette{ fromFile = "C:/Users/imjun/Cardian/ArtSource/palette/cardian.gpl" })
local layers = { spr.layers[1] }
spr.layers[1].name = "sword_start"
do local l = spr:newLayer(); l.name = "coat_start"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "acc_gear"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "pin_crescent"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "slot_weapon"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "slot_coat"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "slot_acc"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "sword_rust"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "coat_wool"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "coat_ordin"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "acc_wrist"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "acc_chain_ring"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "acc_stamp"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "dagger_chain"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "sword_rune"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "sword_iron"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "coat_mana"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "acc_eye_ring"; layers[#layers+1] = l end
do local l = spr:newLayer(); l.name = "acc_ruby"; layers[#layers+1] = l end
spr.frames[1].duration = 0.100
spr:newCel(layers[1], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L0_F0.png" }, Point(0,0))
spr:newCel(layers[2], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L1_F0.png" }, Point(0,0))
spr:newCel(layers[3], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L2_F0.png" }, Point(0,0))
spr:newCel(layers[4], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L3_F0.png" }, Point(0,0))
spr:newCel(layers[5], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L4_F0.png" }, Point(0,0))
spr:newCel(layers[6], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L5_F0.png" }, Point(0,0))
spr:newCel(layers[7], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L6_F0.png" }, Point(0,0))
spr:newCel(layers[8], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L7_F0.png" }, Point(0,0))
spr:newCel(layers[9], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L8_F0.png" }, Point(0,0))
spr:newCel(layers[10], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L9_F0.png" }, Point(0,0))
spr:newCel(layers[11], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L10_F0.png" }, Point(0,0))
spr:newCel(layers[12], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L11_F0.png" }, Point(0,0))
spr:newCel(layers[13], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L12_F0.png" }, Point(0,0))
spr:newCel(layers[14], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L13_F0.png" }, Point(0,0))
spr:newCel(layers[15], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L14_F0.png" }, Point(0,0))
spr:newCel(layers[16], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L15_F0.png" }, Point(0,0))
spr:newCel(layers[17], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L16_F0.png" }, Point(0,0))
spr:newCel(layers[18], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L17_F0.png" }, Point(0,0))
spr:newCel(layers[19], 1, Image{ fromFile = "C:/Users/imjun/Cardian/ArtSource/ui/tmp/ui_equip/L18_F0.png" }, Point(0,0))
spr:saveAs("C:/Users/imjun/Cardian/Assets/Art/UI/ui_equip.aseprite")
spr:close()
