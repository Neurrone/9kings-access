"""Check description files against GUIDE.md: sentences, banned words, figures of speech, length.

check.py FILE [FILE ...]
"""
import json, re, sys

BANNED = re.compile(r"\b(now|still|already|yet|again|anymore|no longer|used to|ha(s|ve) (been|become|grown|turned)|new|newly|also|instead|upgraded|extra|"
                    r"models?|textures?|sprites?|pixels?|pixelated|renders?|assets?|seems?|appears?|image|picture shows|we see)\b|—", re.I)
FIGURE = re.compile(r"\b(like a|like an|as if|as though|crossed with|fit for|something out of|as \w+ as|cheerful|cozy|snug|jolly|proud|menacing|"
                    r"sinister|brooding|dignified|stately|serene|looms?|looming|squats?|huddled?|pokes?|swoops?|sweeps?|hugs?|spills?|tumbles?|"
                    r"blazing|blood[- ]red|monstrous)\b", re.I)
ABSTRACT = re.compile(r"\b(shapes?|clusters?|mass(es)?|blobs?|blocks?|bands?|streaks?|patch(es)?|fragments?|marks?|lumps?|forms?)\b", re.I)


def check(path):
    data = json.load(open(path))
    bad = 0
    for name, sentences in data.items():
        if not isinstance(sentences, list) or not sentences:
            print(name, "- not a list of sentences"); bad += 1; continue
        for s in sentences:
            if not re.match(r"^[A-Z\"'0-9].*[.!?]$", s):
                print(name, "- not a sentence:", s); bad += 1
            for m in BANNED.finditer(s):
                print(name, "- banned word:", m.group(0), "in:", s); bad += 1
            for m in FIGURE.finditer(s):
                print(name, "- figure? (check):", m.group(0), "in:", s)
            for m in ABSTRACT.finditer(s):
                print(name, "- abstract? (check):", m.group(0), "in:", s)
        if re.match(r"^(It|They|This|These|The \w+ is)\b", sentences[0]):
            print(name, "- opens by naming or pointing:", sentences[0]); bad += 1
        words = len(" ".join(sentences).split())
        print(f"{name}: {words} words")
    return bad


if __name__ == "__main__":
    total = sum(check(p) for p in sys.argv[1:])
    print("problems:", total)
    sys.exit(1 if total else 0)
