"""Falha se a cobertura de um pacote (assembly) ficar abaixo do mínimo.

Uso: coverage_gate.py <coverage.cobertura.xml> <pacote> <linhas-min> <ramos-min>
"""
import sys
import xml.etree.ElementTree as ET

arquivo, pacote, linhas_min, ramos_min = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
raiz = ET.parse(arquivo).getroot()
alvo = next((p for p in raiz.iter("package") if p.get("name") == pacote), None)
if alvo is None:
    sys.exit(f"pacote {pacote} não encontrado em {arquivo}")

linhas, ramos = float(alvo.get("line-rate")), float(alvo.get("branch-rate"))
print(f"{pacote}: linhas {linhas:.1%} (mín. {linhas_min:.0%}), ramos {ramos:.1%} (mín. {ramos_min:.0%})")
if linhas < linhas_min or ramos < ramos_min:
    sys.exit("cobertura abaixo do mínimo")
