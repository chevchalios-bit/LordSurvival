"""P12: Leuchten nach Lampenregel (Lord 15.12., Master v19 S21 Nachtrag): durchsichtiger verschmutzter Schirm, Birne/Roehre sichtbar. Ueberschreibt die GLBs in den Ursprungs-Wellen."""
import sys, os
sys.argv = [sys.argv[0]]
import p2_ausstattung as p2, p7_familien as p7
p2.OUT = r"I:\LordSurvival\_neue_bloecke\welle16_p2_p5_ausstattung\glb"; p7.OUT = r"I:\LordSurvival\_neue_bloecke\welle17_p7_familien\glb"
p2.hallenleuchte("ls_block_hallenleuchte_haengend_1x1"); p2.hallenleuchte("ls_block_hallenleuchte_haengend_1x1_abgehaengt", "abgehaengt"); p2.hallenleuchte("ls_block_hallenleuchte_haengend_1x1_zerbrochen", "zerbrochen")
p2.wandleuchte("ls_block_wandleuchte_aussen_1x1"); p2.wandleuchte("ls_block_wandleuchte_aussen_1x1_zerbrochen", "zerbrochen")
p2.einbauleuchte("ls_block_vordach_einbauleuchte_1x1"); p2.einbauleuchte("ls_block_vordach_einbauleuchte_1x1_zerbrochen", "zerbrochen")
p7.laterne("ls_block_laterne_haengend_1x1"); p7.laterne("ls_block_laterne_haengend_1x1_zerbrochen", "zerbrochen")
