"""What monsters do, read from their behaviours (source/WorldServer/logic/db): a small reader for
the C# the behaviours are written in, and the state machine it builds, for the wiki (wiki_site.py).

A behaviour is a tree of States; a monster is in one leaf at a time, running the behaviours of that
leaf and of every state above it. States that only hand over to each other on a timer are one
phase (an attack rotation); a health threshold, a monster dying or a player coming near starts the
next."""
import glob
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
LOGIC = os.path.join(HERE, "..", "source", "WorldServer", "logic")


# --- reading the C# ---------------------------------------------------------------------------
TOKEN = re.compile(r'''
    (?P<ws>\s+|//[^\n]*|/\*.*?\*/)
  | (?P<str>@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\])*")
  | (?P<chr>'(?:\\.|[^'\\])')
  | (?P<num>0x[0-9A-Fa-f]+|\d+\.?\d*(?:[eE][-+]?\d+)?[fFdDmM]?|\.\d+[fFdD]?)
  | (?P<id>[A-Za-z_]\w*)
  | (?P<op>=>|==|!=|<=|>=|&&|\|\||\?\?|\?\.|[-+*/%<>!?:.,;=(){}\[\]&|^~])
''', re.S | re.X)


def tokens(text):
    out, pos = [], 0
    while pos < len(text):
        m = TOKEN.match(text, pos)
        if not m:
            pos += 1  # something this reader doesn't know (a stray character): skip it
            continue
        pos = m.end()
        kind = m.lastgroup
        if kind == "ws":
            continue
        out.append((kind, m.group(kind)))
    out.append(("end", ""))
    return out


class New:
    """new Name(args): args are (name or None, value)."""
    __slots__ = ("name", "args")

    def __init__(self, name, args):
        self.name, self.args = name, args

    def __repr__(self):
        return "%s(%s)" % (self.name, ", ".join((k + ": " if k else "") + repr(v) for k, v in self.args))


class Call(New):
    pass


class Raw:
    """Something not worth reading (a lambda, a block)."""
    def __repr__(self):
        return "?"


class Lambda(Raw):
    """x => expr, kept to be read again with what x is (states made one a number)."""
    def __init__(self, reader, start, params):
        self.reader, self.start, self.params = reader, start, params

    def read(self, *values):
        p = Parser("", self.reader.elder, dict(self.reader.consts, **dict(zip(self.params, values))),
                   self.reader.depth + 1, self.reader.file)
        p.t, p.i = self.reader.t, self.start
        return p.expr()


class Ref(str):
    """A name: a constant, an enum's member (ConditionEffectIndex.Slowed)."""


class Parser:
    def __init__(self, text, elder=False, consts=None, depth=0, file=None):
        self.t = tokens(text)
        self.file = file
        self.i = 0
        self.elder = elder
        self.consts = CONSTS if consts is None else consts
        self.depth = depth

    def peek(self, k=0):
        return self.t[min(self.i + k, len(self.t) - 1)]

    def take(self):
        tok = self.t[self.i]
        self.i = min(self.i + 1, len(self.t) - 1)
        return tok

    def accept(self, op):
        if self.peek()[1] == op and self.peek()[0] in ("op", "id"):
            self.take()
            return True
        return False

    def skip_balanced(self):
        """From an opening bracket to its closing one."""
        depth = 0
        while True:
            kind, v = self.take()
            if kind == "end":
                return
            if v in "([{" and kind == "op":
                depth += 1
            elif v in ")]}" and kind == "op":
                depth -= 1
                if depth <= 0:
                    return

    def args(self, close=")"):
        out = []
        if self.accept(close):
            return out
        while True:
            name = None
            if self.peek()[0] == "id" and self.peek(1)[1] == ":" and self.peek(1)[0] == "op":
                name = self.take()[1]
                self.take()
            if self.peek()[1] == "." and self.peek(1)[1] == ".":  # [a, .. more, b]
                self.take(); self.take()
                more = self.expr()
                out += [(None, x) for x in more[1]] if isinstance(more, tuple) and more[0] == "list" else [(None, more)]
            else:
                out.append((name, self.expr()))
            if self.accept(","):
                if self.accept(close):  # a trailing comma
                    return out
                continue
            if not self.accept(close):
                # something unread: skip to the end of this list
                depth = 0
                while self.peek()[0] != "end":
                    v = self.peek()[1]
                    if v in "([{":
                        depth += 1
                    elif v in ")]}":
                        if depth == 0:
                            break
                        depth -= 1
                    self.take()
                self.accept(close)
            return out

    def expr(self):
        # a lambda: x => ..., (a, b) => ...
        if self.peek()[0] == "id" and self.peek(1)[1] == "=>":
            param = self.take()[1]
            self.take()
            return self.lambda_body([param])
        if self.peek()[1] == "(":
            j, depth = self.i, 0
            while j < len(self.t):
                v = self.t[j][1]
                if v == "(":
                    depth += 1
                elif v == ")":
                    depth -= 1
                    if depth == 0:
                        break
                j += 1
            if j + 1 < len(self.t) and self.t[j + 1][1] == "=>":
                self.i = j + 2
                return self.lambda_body()
        cond = self.binary(0)
        if self.accept("?"):
            a = self.expr()
            self.accept(":")
            b = self.expr()
            # elder ? x : y: the version this reading is for
            if isinstance(cond, Ref) and cond == "elder":
                return a if self.elder else b
            if isinstance(cond, bool):
                return a if cond else b
            return b if isinstance(b, (New, int, float, str)) else a
        return cond

    def run_block(self):
        """A helper's body run as far as this reader can: locals, lists built with Add and AddRange,
        both sides of an if, loops left out; what it returns."""
        env = self.consts
        while self.peek()[0] != "end":
            kind, v = self.peek()
            if v in ("{", "}", ";"):
                self.take()
                continue
            if v in ("if", "while", "using", "lock"):
                self.take()
                if self.peek()[1] == "(":
                    self.skip_balanced()
                continue
            if v in ("foreach", "for", "else", "switch", "do"):
                self.take()
                if self.peek()[1] == "(":
                    self.skip_balanced()
                if v == "else" and self.peek()[1] == "if":
                    continue
                self.skip_statement()
                continue
            if v == "return":
                self.take()
                return self.expr()
            # Type name = expr;  var name = expr;  name = expr;
            j, names_seen = self.i, []
            while self.t[j][0] == "id" or self.t[j][1] in ("<", ">", ",", "[", "]", "."):
                if self.t[j][0] == "id":
                    names_seen.append(self.t[j][1])
                j += 1
            if self.t[j][1] == "=" and names_seen:
                self.i = j + 1
                env[names_seen[-1]] = self.expr()
                continue
            # name.Add(x); name.AddRange(xs); name.Insert(i, x);
            if kind == "id" and self.peek(1)[1] == "." and self.peek(2)[1] in ("Add", "AddRange", "Insert") and self.peek(3)[1] == "(":
                target, method = v, self.peek(2)[1]
                self.i += 4
                got = [a for _, a in self.args(")")]
                if method == "Insert":
                    got = got[1:]
                cur = env.get(target)
                items = list(cur[1]) if isinstance(cur, tuple) and cur[0] == "list" else []
                for g in got:
                    if method == "AddRange" and isinstance(g, tuple) and g[0] == "list":
                        items.extend(g[1])
                    elif isinstance(g, (New, tuple)):
                        items.append(g)
                env[target] = ("list", items)
                continue
            self.skip_statement()
        return None

    def skip_statement(self):
        if self.peek()[1] == "{":
            self.skip_balanced()
            return
        depth = 0
        while self.peek()[0] != "end":
            v = self.take()[1]
            if v in "([{":
                depth += 1
            elif v in ")]}":
                depth -= 1
            elif v == ";" and depth <= 0:
                return

    def lambda_body(self, params=None):
        if self.peek()[1] == "{":
            self.skip_balanced()
            return Raw()
        start = self.i
        self.expr()
        return Lambda(self, start, params) if params else Raw()

    OPS = [("??",), ("||",), ("&&",), ("==", "!="), ("<", ">", "<=", ">="), ("+", "-"), ("*", "/", "%")]

    def binary(self, level):
        if level == len(self.OPS):
            return self.unary()
        left = self.binary(level + 1)
        while self.peek()[0] == "op" and self.peek()[1] in self.OPS[level]:
            # a generic's < > is read in postfix(); here they're comparisons
            op = self.take()[1]
            right = self.binary(level + 1)
            left = self.arith(op, left, right)
        return left

    @staticmethod
    def arith(op, a, b):
        if isinstance(a, (int, float)) and isinstance(b, (int, float)) and not isinstance(a, bool):
            try:
                return {"+": a + b, "-": a - b, "*": a * b, "/": a / b if b else 0, "%": a % b if b else 0}.get(op, a)
            except Exception:
                return a
        if op == "??":
            return a
        if op == "+" and isinstance(a, str) and isinstance(b, (str, int)) and not isinstance(a, Ref):
            return a + str(b)
        return a

    def unary(self):
        if self.accept("-"):
            v = self.unary()
            return -v if isinstance(v, (int, float)) else v
        if self.accept("!") or self.accept("+"):
            return self.unary()
        if self.peek()[1] == "(" and self.peek(1)[0] == "id" and self.peek(2)[1] == ")" and \
                self.peek(1)[1] in ("int", "float", "double", "ushort", "short", "byte", "uint", "long"):
            self.take(); self.take(); self.take()  # a cast
            v = self.unary()
            return int(v) if isinstance(v, float) and self.t[self.i - 1][1] != "" else v
        return self.postfix()

    def postfix(self):
        v = self.primary()
        while True:
            if self.peek()[1] in (".", "?.") and self.peek(1)[0] == "id":
                self.take()
                member = self.take()[1]
                # a list joined to another (O2Stars().Concat(new IStateChildren[] { ... }).ToArray())
                if member in ("Concat", "Append", "Prepend") and self.peek()[1] == "(":
                    self.take()
                    more = [x for _, x in self.args(")")]
                    items = lambda x: x[1] if isinstance(x, tuple) and x[0] == "list" else ([x] if isinstance(x, New) else [])
                    joined = [i for x in more for i in items(x)]
                    v = ("list", (joined + items(v)) if member == "Prepend" else (items(v) + joined))
                    continue
                if member in ("ToArray", "ToList") and self.peek()[1] == "(":
                    self.take()
                    self.accept(")")
                    continue
                # one state a number: Enumerable.Range(0, 8).Select(c => new State("R-" + c, ...))
                if member == "Select" and isinstance(v, Call) and v.name == "Enumerable.Range" and self.peek()[1] == "(":
                    self.take()
                    given = self.args(")")
                    first, count = [x for _, x in v.args]
                    make = given[0][1]
                    if isinstance(make, Lambda) and isinstance(first, int) and isinstance(count, int) and self.depth < 8:
                        made = [make.read(first + k) for k in range(count)]
                        if made and all(isinstance(s, New) and s.name == "State" for s in made):
                            v = ("list", made)
                            continue
                    v = Call(v.name + "." + member, given)
                    continue
                # one behaviour a number of a list: angles.Select(angle => new TossObject(..., angle))
                if member == "Select" and isinstance(v, tuple) and v[1] and self.peek()[1] == "(" and \
                        all(isinstance(x, (int, float)) for x in v[1]) and self.depth < 8:
                    self.take()
                    make = self.args(")")[0][1]
                    made = [make.read(x) for x in v[1]] if isinstance(make, Lambda) else []
                    if made and all(isinstance(x, New) for x in made):
                        v = ("list", made)
                    continue
                # a list filtered or reshaped (Where, OfType<State>(), SelectMany...): kept as it was
                if isinstance(v, tuple) and self.peek()[1] in ("(", "<"):
                    if self.peek()[1] == "<":
                        self.skip_generic()
                    if self.accept("("):
                        self.args(")")
                    continue
                if isinstance(v, Ref):
                    v = Ref(v + "." + member)
                elif isinstance(v, Call):
                    v = Call(v.name + "." + member, v.args)
                else:
                    v = Ref(member)
            elif self.peek()[1] == "(" and isinstance(v, Ref):
                self.take()
                v = self.call(str(v), self.args(")"))
            elif self.peek()[1] == "[" and isinstance(v, (Ref, Call)):
                self.skip_balanced()
            else:
                return v

    def call(self, name, args):
        short = name.split(".")[-1]
        # the elder builders: N("x"), E("x"), Elder... return the regular name; Cd(ms) the time
        if short in ("N", "E", "ElderOr", "ElderDefines") and args and isinstance(args[0][1], str):
            s = args[0][1]
            return ("Elder " + s) if self.elder and short in ("N", "E", "ElderOr") else s
        if short in ("Cd", "ElderCooldown") and args and isinstance(args[0][1], (int, float)):
            return args[0][1]
        # a helper that builds states (O2Henchmen("Henchmen", "", 3, ...)): read its body with these arguments
        defs = methods().get(short)
        if defs and self.depth < 8:
            # the one in the same file (helpers in different files may share a name)
            file, ret, params, body = next((x for x in defs if x[0] == self.file), defs[0])
            pos = [v for k, v in args if k is None]
            kw = {k: v for k, v in args if k}
            bound = dict(self.consts)
            for i, (pname, is_params, default) in enumerate(params):
                if is_params:
                    bound[pname] = ("list", pos[i:])
                    break
                if pname in kw:
                    bound[pname] = kw[pname]
                elif i < len(pos):
                    bound[pname] = pos[i]
                elif default is not None:
                    bound[pname] = Parser(default, self.elder, dict(self.consts), self.depth + 1, file).expr()
            sub = Parser(body, self.elder, bound, self.depth + 1, file)
            got = (sub.run_block() if body.lstrip().startswith("{") else sub.expr()) if body else None
            if isinstance(got, New) and not got.name:
                got.name = ret  # `=> new(...)`: the type is the one the helper returns
            if isinstance(got, New) or (isinstance(got, tuple) and got[1]):
                return got
            # a helper this reader can't follow (it builds its list in a loop): what it was given
            given = []
            for _, v in args:
                if isinstance(v, New):
                    given.append(v)
                elif isinstance(v, tuple) and v[0] == "list":
                    given.extend(x for x in v[1] if isinstance(x, (New, tuple)))
            if ret == "State":
                label = next((v for _, v in args if isinstance(v, str) and not isinstance(v, Ref)), "")
                return New("State", [(None, label)] + [(None, g) for g in given])
            return ("list", given)
        return Call(name, args)

    def primary(self):
        kind, v = self.take()
        if kind == "num":
            if v.startswith(("0x", "0X")):
                return int(v, 16)
            s = v.rstrip("fFdDmM")
            return float(s) if ("." in s or "e" in s.lower()) else int(s)
        if kind == "str":
            if v.startswith("@"):
                return v[2:-1].replace('""', '"')
            s = v[v.index('"') + 1:-1]
            return s.encode("utf-8").decode("unicode_escape").encode("latin-1", "ignore").decode("utf-8", "ignore") \
                if "\\" in s else s
        if kind == "chr":
            return v[1:-1]
        if kind == "id":
            if v == "new":
                return self.new()
            if v in ("true", "false"):
                return v == "true"
            if v == "null":
                return None
            if v in self.consts:
                return self.consts[v]
            if v == "elder" and "elder" not in self.consts:
                return Ref(v)
            return Ref(v)
        if v == "(":
            e = self.expr()
            self.accept(")")
            return e
        if v == "[":
            return ("list", [a for _, a in self.args("]")])
        if v == "{":
            return ("list", [a for _, a in self.args("}")])
        return Raw()

    def new(self):
        name = ""
        while self.peek()[0] == "id" or self.peek()[1] == ".":
            name += self.take()[1]
        if self.peek()[1] == "<":
            self.skip_generic()
        if self.peek()[1] == "[":  # new X[] { ... }
            self.skip_balanced()
            if self.peek()[1] == "{":
                self.take()
                return ("list", [a for _, a in self.args("}")])
            return ("list", [])
        args = []
        if self.accept("("):
            args = self.args(")")
        if name in ("List", "HashSet") and self.peek()[1] != "{":
            return ("list", [a for _, a in args if isinstance(a, tuple)][0][1] if any(isinstance(a, tuple) for _, a in args) else [])
        if name in ("List", "HashSet"):
            self.take()
            return ("list", [a for _, a in self.args("}")])
        if self.peek()[1] == "{":  # an initializer: new X { A = 1 }
            self.take()
            inits = []
            while not self.accept("}") and self.peek()[0] != "end":
                if self.peek()[0] == "id" and self.peek(1)[1] == "=":
                    k = self.take()[1]
                    self.take()
                    inits.append((k, self.expr()))
                else:
                    inits.append((None, self.expr()))
                self.accept(",")
            args += inits
        return New(name.split(".")[-1], args)

    def skip_generic(self):
        depth = 0
        while True:
            v = self.take()[1]
            if v == "<":
                depth += 1
            elif v == ">":
                depth -= 1
                if depth == 0:
                    return
            elif v == "" or v in ";{":
                return


# --- the behaviour files' own constants and helpers ---------------------------------------------
CONSTS = {}
METHODS = None
HELPER = re.compile(r'^[ \t]*(?:(?:private|public|internal|protected|static|readonly)\s+)*'
                    r'(State|State\[\]|IStateChildren|IStateChildren\[\]|IEnumerable<IStateChildren>|List<IStateChildren>|'
                    r'Behavior|Behavior\[\]|Transition|IStateChildren\[\]\[\]|\w+Transition|Shoot|Shoot\[\])'
                    r'\s+([A-Z]\w*)\s*\(', re.M)
INIT_FILES = {}  # the start of each .Init block -> its file


def _balanced(text, j, open_ch, close_ch):
    """The index just past the bracket closing the one at text[j]."""
    depth = 0
    while j < len(text):
        c = text[j]
        if c == '"':
            j += 1
            while j < len(text) and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
        elif c == open_ch:
            depth += 1
        elif c == close_ch:
            depth -= 1
            if depth == 0:
                return j + 1
        j += 1
    return j


def methods():
    """{name: ([(param, is params, default text)], body expression text)}: the helpers the behaviour
    files build states with, and their string and number constants (into CONSTS)."""
    global METHODS
    if METHODS is not None:
        return METHODS
    METHODS = {}
    files = glob.glob(os.path.join(LOGIC, "db", "*.cs")) + [os.path.join(LOGIC, "BehaviorDb.cs")]
    for path in files:
        text = open(path, encoding="utf-8-sig").read()
        for k, v in re.findall(r'\bconst string (\w+)\s*=\s*"([^"]*)"\s*;', text):
            CONSTS.setdefault(k, v)
        for k, v in re.findall(r'\bconst (?:int|double|float) (\w+)\s*=\s*(-?[0-9.]+)[fd]?\s*;', text):
            CONSTS.setdefault(k, float(v) if "." in v else int(v))
        for m in re.finditer(r'\.Init(?:Doomed)?\(', text):
            INIT_FILES.setdefault(re.sub(r"\s+", " ", text[m.start():m.start() + 160]), path)
        for m in HELPER.finditer(text):
            ret, name = m.group(1), m.group(2)
            j = _balanced(text, m.end() - 1, "(", ")")
            params_text = text[m.end():j - 1]
            rest = text[j:].lstrip()
            if rest.startswith("=>"):
                body_start = j + text[j:].index("=>") + 2
                end, depth, k = body_start, 0, body_start
                while k < len(text):
                    c = text[k]
                    if c == '"':
                        k += 1
                        while k < len(text) and text[k] != '"':
                            k += 2 if text[k] == "\\" else 1
                    elif c in "([{":
                        depth += 1
                    elif c in ")]}":
                        depth -= 1
                    elif c == ";" and depth == 0:
                        break
                    k += 1
                body = text[body_start:k]
            elif rest.startswith("{"):
                b0 = j + text[j:].index("{")
                body = text[b0:_balanced(text, b0, "{", "}")]  # a block: run_block() reads it
            else:
                body = ""
            params, depth, cur = [], 0, ""
            for ch in params_text + ",":
                if ch in "(<[{":
                    depth += 1
                elif ch in ")>]}":
                    depth -= 1
                if ch == "," and depth == 0:
                    p = cur.strip()
                    if p:
                        decl, _, default = p.partition("=")
                        params.append((decl.split()[-1], decl.strip().startswith("params "), default.strip() or None))
                    cur = ""
                else:
                    cur += ch
            METHODS.setdefault(name, []).append((path, ret, params, body))
    return METHODS


def helpers_of(block):
    """The text of the helpers a monster's .Init block uses, and of those they use, from its own file."""
    path = INIT_FILES.get(re.sub(r"\s+", " ", block[:160])) if methods() else None
    if path is None:
        return ""
    out, todo, seen = [], [block], set()
    while todo:
        for name in re.findall(r"\b([A-Z]\w*)\(", todo.pop()):
            if name in seen:
                continue
            seen.add(name)
            for file, _, _, body in methods().get(name, []):
                if file == path:
                    out.append(body)
                    todo.append(body)
    return "\n".join(out)


# --- the constructors' parameter names --------------------------------------------------------
def signatures():
    """{class: [[param names] for each constructor]}, from behaviors/ and transitions/."""
    sigs = {}
    for path in glob.glob(os.path.join(LOGIC, "**", "*.cs"), recursive=True):
        text = open(path, encoding="utf-8-sig").read()
        for m in re.finditer(r'\bpublic\s+(\w+)\s*\(', text):
            name = m.group(1)
            if not name[:1].isupper():
                continue
            # the parameter list, brackets and all
            j, depth = m.end(), 1
            while j < len(text) and depth:
                if text[j] == "(":
                    depth += 1
                elif text[j] == ")":
                    depth -= 1
                j += 1
            params = text[m.end():j - 1]
            names, depth, cur = [], 0, ""
            for ch in params + ",":
                if ch in "(<[{":
                    depth += 1
                elif ch in ")>]}":
                    depth -= 1
                if ch == "," and depth == 0:
                    p = cur.split("=")[0].strip()
                    if p:
                        names.append((p.split()[-1], p.startswith("params ")))
                    cur = ""
                else:
                    cur += ch
            sigs.setdefault(name, []).append(names)
    return sigs


SIGS = None


def named(node):
    """A New's arguments by parameter name, from its constructor ({"_rest": [...]} for params)."""
    global SIGS
    if SIGS is None:
        SIGS = signatures()
    pos = [v for k, v in node.args if k is None]
    kw = {k: v for k, v in node.args if k}
    best = None
    for params in SIGS.get(node.name, []):
        fits = all(k in [p for p, _ in params] for k in kw)
        has_params = params and params[-1][1]
        if fits and (len(pos) <= len(params) or has_params):
            # the one that takes the most of what's given, the fewest left over
            score = (len(pos) <= len(params) or has_params, -abs(len(params) - len(pos)))
            if best is None or score > best[0]:
                best = (score, params)
    out = dict(kw)
    if best:
        params = best[1]
        for i, v in enumerate(pos):
            if i < len(params) and not params[i][1]:
                out[params[i][0]] = v
            else:
                rest_name = params[-1][0] if params and params[-1][1] else "_rest"
                out.setdefault(rest_name, [])
                if isinstance(out[rest_name], list):
                    out[rest_name].append(v)
    else:
        out["_pos"] = pos
    return out


# --- the state machine ------------------------------------------------------------------------
class St:
    __slots__ = ("name", "parent", "states", "behaviors", "transitions", "path")

    def __init__(self, name, parent):
        self.name, self.parent = name, parent
        self.states, self.behaviors, self.transitions = [], [], []
        self.path = (parent.path + [self]) if parent else [self]

    def first_leaf(self):
        s = self
        while s.states:
            s = s.states[0]
        return s

    def leaves(self):
        if not self.states:
            return [self]
        return [l for s in self.states for l in s.leaves()]

    def all_behaviors(self):
        """What runs in this leaf: its own and every state's above it."""
        return [b for s in self.path for b in s.behaviors]


def is_transition(name):
    return name.endswith("Transition") or name == "GuestsGone"


def build(node, parent=None):
    st = St("", parent)
    for k, v in node.args:
        if isinstance(v, str) and not isinstance(v, Ref) and not st.name and not st.states and not st.behaviors:
            st.name = v
        elif isinstance(v, New) and v.name == "State":
            st.states.append(build(v, st))
        elif isinstance(v, New) and is_transition(v.name):
            st.transitions.append(v)
        elif isinstance(v, (New, Call)):
            st.behaviors.append(v)
        elif isinstance(v, tuple) and v[0] == "list":
            for x in _items(v):
                if isinstance(x, New) and x.name == "State":
                    st.states.append(build(x, st))
                elif isinstance(x, New) and is_transition(x.name):
                    st.transitions.append(x)
                elif isinstance(x, (New, Call)):
                    st.behaviors.append(x)
    return st


def _items(v):
    """A list's items, lists inside it opened out."""
    for x in v[1]:
        if isinstance(x, tuple) and x[0] == "list":
            for y in _items(x):
                yield y
        else:
            yield x


TIMED = {"TimedTransition", "TimedRandomTransition", "TimedPatternTransition", "FreshRandomTransition"}


def targets(tr):
    a = named(tr)
    out = []
    for key in ("targetState", "states", "_rest"):
        v = a.get(key)
        if isinstance(v, str):
            out.append(v)
        elif isinstance(v, list):
            out.extend(x for x in v if isinstance(x, str))
    if tr.name == "PlayerTextTransition":
        out = [a.get("targetState")] if isinstance(a.get("targetState"), str) else out[:1]
    if tr.name == "GuestsGone":
        out = [a.get("target")]
    if tr.name in ("EntitiesNotExistsTransition", "KilledSinceEntryTransition"):
        out = [a["targetState"]] if isinstance(a.get("targetState"), str) else []
    return [t for t in out if t]


class Machine:
    """A monster's behaviour: its states, and the phases they make."""

    def __init__(self, root, loose):
        self.root = root
        self.loose = loose  # behaviours given beside the root state (Init("x", new State(...), new Shoot(...)))
        self.by_name = {}
        self._index(root)

    def _index(self, s):
        if s.name:
            self.by_name[s.name] = s
        for c in s.states:
            self._index(c)

    def edges(self):
        """[(from leaf, to leaf, transition)]: a transition in a state works in every leaf under it."""
        out = []

        def walk(s):
            for tr in s.transitions:
                if tr.name == "ArenaTransition" and named(tr).get("inArena", True) is not False:
                    continue
                for t in targets(tr):
                    dest = self.by_name.get(t)
                    if dest is None:
                        continue
                    for leaf in s.leaves():
                        out.append((leaf, dest.first_leaf(), tr))
            for c in s.states:
                walk(c)
        walk(self.root)
        return out

    def phases(self):
        """[(how it starts: a transition or None, [leaves in the order they come])], in the order they come.
        Leaves joined by timers are one phase."""
        start = self.root.first_leaf()
        edges = self.edges()
        group = {}

        def find(x):
            while group.get(x, x) is not x:
                x = group[x]
            return x
        for a, b, tr in edges:
            if tr.name in TIMED:
                ra, rb = find(a), find(b)
                if ra is not rb:
                    group[rb] = ra
        # walk from the start: a phase's leaves in the order its timers go through them, then on to the
        # phases its events lead to
        order, seen_groups, queue = [], set(), [(None, start)]
        while queue:
            how, leaf = queue.pop(0)
            g = find(leaf)
            if g in seen_groups:
                continue
            seen_groups.add(g)
            members, todo, seen = [], [leaf], set()
            while todo:
                x = todo.pop(0)
                if x in seen:
                    continue
                seen.add(x)
                members.append(x)
                todo.extend(b for a, b, tr in edges if a is x and tr.name in TIMED and find(b) is g)
            # anything else in the group the timers didn't reach from here
            members += [x for x in self.root.leaves() if find(x) is g and x not in seen]
            order.append((how, members))
            for a, b, tr in edges:
                if a in seen and tr.name not in TIMED and find(b) not in seen_groups:
                    queue.append((tr, b))
        return order


def machine(block, elder=False, consts=None):
    """A Machine from an .Init(...) block's text, or None."""
    methods()
    file = INIT_FILES.get(re.sub(r"\s+", " ", block[:160]))
    p = Parser(block, elder, consts, file=file)
    # to the Init's opening bracket
    while p.peek()[0] != "end" and not (p.peek()[1] == "Init" or p.peek()[1] == "InitDoomed"):
        p.take()
    if p.peek()[0] == "end":
        return None
    p.take()
    if not p.accept("("):
        return None
    args = p.args(")")
    root, loose = None, []
    for k, v in args[1:]:
        if isinstance(v, New) and v.name == "State" and root is None:
            root = build(v)
        elif isinstance(v, New) and not is_transition(v.name):
            loose.append(v)
    if root is None:
        root = St("", None)
    root.behaviors.extend(b for b in loose if not is_loot(b.name))
    return Machine(root, loose)


LOOT = re.compile(r"Loot$|^Threshold$|^MostDamagers$|^OnlyOne$|Drops?$|^SeasonalThreshold$|^Tier")


def is_loot(name):
    return bool(LOOT.search(name))


# --- in words ---------------------------------------------------------------------------------


def num(v, default=0):
    if isinstance(v, bool):
        return default
    if isinstance(v, (int, float)):
        return v
    if isinstance(v, New) and v.name == "Cooldown":  # new Cooldown(ms, variance)
        a = named(v)
        return num(a.get("cooldown", a.get("_pos", [default])[0] if a.get("_pos") else default), default)
    return default


def ms(v):
    if isinstance(v, New):
        pos = [x for k, x in v.args if k is None]
        return num(pos[0]) if pos else 0
    return num(v)


def names(v):
    """A child's name, or a list's."""
    if isinstance(v, str) and not isinstance(v, Ref):
        return [v]
    if isinstance(v, tuple) and v[0] == "list":
        return [x for x in v[1] if isinstance(x, str) and not isinstance(x, Ref)]
    if isinstance(v, list):
        return [x for x in v if isinstance(x, str) and not isinstance(x, Ref)]
    return []


def effect(v):
    """ConditionEffectIndex.Slowed -> Slowed."""
    return str(v).split(".")[-1] if isinstance(v, str) else ""


EFFECT_WORDS = {"ArmorBroken": "Armor Broken", "Bleeding": "Bleeding", "Paralyzed": "Paralyzed", "Stunned": "Stunned",
                "Slowed": "Slowed", "Weak": "Weak", "Confused": "Confused", "Quiet": "Silenced", "Silenced": "Silenced",
                "Blind": "Blind", "Hallucinating": "Hallucinating", "Drunk": "Drunk", "Sick": "Sick", "Dazed": "Dazed",
                "Petrify": "Petrified", "Petrified": "Petrified", "Curse": "Cursed", "Cursed": "Cursed",
                "Darkness": "Darkness", "Exposed": "Exposed", "Unstable": "Unstable", "Bleed": "Bleeding"}

# special attacks the behaviour files share, as a player sees them
SPECIAL = {
    "LarvaPuke": "pukes on the ground round itself",
    "MammothFans": "fires four fans that widen",
    "SwarmStars": "grows rings of stars round itself that burst",
    "SwarmBombs": "throws bombs three ways",
    "Starfall": "calls down strikes on marked ground: step out of the marks before they fill",
    "LeapStrike": "leaps at a player and slams down where it lands",
    "SweepingArms": "sends arms of danger sweeping round the room",
    "LavaVeins": "cracks veins of lava across the floor",
    "TideSweep": "rolls waves across the floor, with gaps to stand in",
    "FloodArena": "floods the room from its edges",
    "ChangeGround": "changes the floor",
    "PaintFloor": "changes the floor",
    "ConditionAura": "has an aura",
    "Vanish": "vanishes",
    "ThiefBlink": "blinks from place to place",
    "Swirl": "swirls round its target",
    "ShootFormation": "fires walls of shots",
    "HealSelf": "heals itself",
    "HealGroup": "heals its allies",
    "HealEntity": "heals its allies",
    "RealmHeal": "heals its allies",
    "HealOthers": "heals its allies",
    "Broadsides": "has cannons fire across its room from the walls",
    "ShootRandomDirection": "leaves shots drifting every way",
    "FungalSlam": "slams the ground round itself",
    "FungalLob": "lobs bombs beside you",
    "FungalDash": "dashes at you",
    "FungalBurst": "fires bursts that turn as they go",
    "FungalSwing": "fires a fan that opens and closes",
    "FungalLine": "fires a wall of shots at once",
    "BlastLeaving": "bursts beside you",
    "ArachnaScatter": "scatters shots every way",
    "StalkerTrail": "leaves a slowing web round itself",
    "ArachnaSpoke": "fires along its lines of web",
    "DropObject": "drops bombs",
    "MwPulse": "bursts all round itself as it lands",
    "MwLob": "lobs bombs at you",
    "MwConeShoot": "fires fans of shots",
    # Belladonna
    "SeedRing": "is circled by a ring of seeds that fire spears outwards",
    "GrowFlowers": "grows flowers all over the garden that fire all round themselves",
    "BudGuard": "is guarded by four buds that fire spears",
    "Lunge": "lunges at somebody and bursts where it lands",
    "BombPattern": "throws bombs at marked circles",
}

MOVES = [  # the first that's there says how it moves
    ("Charge", "charges at you"), ("LeapStrike", None), ("Follow", "chases you"), ("NewFollow", "chases you"),
    ("Protect", None), ("Orbit", None), ("Circle", "circles round"), ("CircleArena", "circles the room"), ("CircleSpawn", "paces round its spot"),
    ("Swirl", None), ("TangentChase", "darts round you"), ("CircleInPlace", None), ("StayBack", "keeps its distance"), ("BackAndForth", "paces back and forth"),
    ("MoveLine", "moves about the room"), ("MoveTo", "moves about the room"), ("MoveTo2", "moves about the room"),
    ("MoveTo3", "moves about the room"), ("Wander", "wanders"), ("NewWander", "wanders"), ("RoamGarden", "walks about the garden"),
]
STAYS = ("StayCloseToSpawn", "ReturnToSpawn")


def flatten(behaviors):
    """Behaviours inside the ones that only arrange others (Prioritize, Sequence, Timed...)."""
    out = []
    for b in behaviors:
        if not isinstance(b, (New, Call)):
            continue
        if isinstance(b, Call):
            continue
        inner = []
        for k, v in b.args:
            if isinstance(v, New) and v.name not in ("Cooldown",) and not is_transition(v.name):
                inner.append(v)
            elif isinstance(v, tuple) and v[0] == "list":
                inner.extend(x for x in v[1] if isinstance(x, New) and not is_transition(x.name))
        if b.name in ("Prioritize", "Sequence", "OrderedBehavior", "Timed", "Duration", "If", "Chance") or (
                inner and b.name not in ("Shoot", "Grenade", "Charge", "Follow", "Wander")):
            out.extend(flatten(inner))
            if b.name not in ("Prioritize", "Sequence", "OrderedBehavior", "Timed", "Duration"):
                out.append(b)
        else:
            out.append(b)
    return out


def join(words, last="and"):
    words = [w for w in words if w]
    if len(words) <= 1:
        return "".join(words)
    return ", ".join(words[:-1]) + " %s %s" % (last, words[-1])


def plural(name):
    if re.search(r"(s|x|ch|sh)$", name):
        return name + "es"
    if re.search(r"[^aeiou]y$", name):
        return name[:-1] + "ies"
    return name + "s"


class Describer:
    """What a monster does, in a player's words: describe(monster) -> {"line", "phases", "taunt"}."""

    def __init__(self, data, who):
        self.d = data
        self.who = who  # a monster's name as players know it
        self._cache = {}

    def shown(self, m):
        """A monster players see and fight (not a helper the fight uses to shoot or mark ground)."""
        o = self.d.objects.get(m) or {}
        el = self.d.elements.get(m)
        if el is not None and (el.find("Invincible") is not None or el.find("Static") is not None and el.find("Projectile") is None):
            return False
        return bool(self.d.texture(m)) and o.get("hp", 0) > 1 and not HELPERS.search(m)

    # its projectiles, from the XML: {index: (damage, [effects], armor piercing)}
    def shots(self, m):
        el = self.d.elements.get(m)
        out = {}
        if el is None:
            return out
        for i, p in enumerate(el.findall("Projectile")):
            pid = p.get("id")
            try:
                pid = int(pid, 0) if pid is not None else i
            except ValueError:
                pid = i
            dmg = _int(p.findtext("Damage")) or _int(p.findtext("MaxDamage")) or _int(p.findtext("MinDamage"))
            fx = []
            for c in p.findall("ConditionEffect"):
                w = EFFECT_WORDS.get((c.text or "").strip())
                if w and w not in fx:
                    fx.append(w)
            out[pid] = (dmg, fx, p.find("ArmorPiercing") is not None)
        return out

    def shoot_words(self, a, proj):
        count = int(num(a.get("count"), 1) or 1)
        angle = num(a.get("shootAngle"), 0) if a.get("shootAngle") is not None else (360.0 / count if count > 1 else 0)
        ring = count > 2 and angle * count >= 300
        rotate = num(a.get("rotateAngle"), 0)
        fixed = a.get("fixedAngle") is not None
        if ring:
            shape = "spinning rings of %d" % count if rotate else "rings of %d" % count
        elif count > 1:
            shape = "pairs of shots" if count == 2 else ("spreads of %d" if angle * (count - 1) > 25 else "bursts of %d") % count
            if rotate:
                shape = "spinning " + shape
        else:
            shape = "a spiral of shots" if rotate else "single shots"
        if not ring and not rotate:
            if fixed:
                shape += " in set directions"
            elif num(a.get("predictive"), 0) >= 0.5:
                shape += " that lead you"
        dmg, fx, ap = proj.get(int(num(a.get("projectileIndex"), 0)), (0, [], False))
        bits = []
        if ap:
            bits.append("pierces armor")
        bits += fx
        return shape, dmg, ", ".join(bits)

    def phase_words(self, m, leaves, proj):
        """{"invuln", "move", "attacks": [text], "summons": [names], "special": [text], "name"}"""
        per_leaf = []
        for leaf in leaves:
            per_leaf.append(flatten(leaf.all_behaviors()))
        everything = [b for bs in per_leaf for b in bs]
        kinds = {b.name for b in everything}
        out = {"attacks": [], "summons": [], "special": [], "cue": "", "invuln": "", "move": "", "patterns": []}
        # invulnerable in every leaf, or only some of the time
        def inv(bs):
            for b in bs:
                if b.name == "ConditionEffectBehavior":
                    e = effect(named(b).get("effect"))
                    if e in ("Invulnerable", "Invincible"):
                        return "inv"
                    if e == "Armored":
                        return "arm"
            return ""
        marks = [inv(bs) for bs in per_leaf]
        if marks and all(x == "inv" for x in marks):
            out["invuln"] = "invulnerable"
        elif "inv" in marks:
            out["invuln"] = "invulnerable at times"
        elif marks and all(x == "arm" for x in marks):
            out["invuln"] = "armored (double defense)"
        # how it moves
        for name, words in MOVES:
            if name in kinds:
                b = next(x for x in everything if x.name == name)
                a = named(b)
                if name == "Protect":
                    words = "guards %s" % self.who(a.get("protectee")) if isinstance(a.get("protectee"), str) else "guards its master"
                elif name == "Orbit":
                    t = a.get("target")
                    words = "circles %s" % self.who(t) if isinstance(t, str) and t else "circles round you"
                elif name == "Swirl":
                    words = "swirls round you"
                elif name == "LeapStrike":
                    words = ""
                out["move"] = words
                break
        if not out["move"] and kinds & set(STAYS):
            out["move"] = "stays near its spot"
        # cues: the fight's own names for its phases
        for b in everything:
            if b.name in ("EncounterCue", "CrucibleCue"):
                c = named(b).get("cue")
                if isinstance(c, str) and not isinstance(c, Ref) and c.strip():
                    out["cue"] = c.strip()
                    break
        # attacks, by pattern (leaf) and all together
        def attacks(bs):
            found = {}  # (verb, shape, extra) -> [damages]
            for b in bs:
                if b.name == "Shoot":
                    shape, dmg, bits = self.shoot_words(named(b), proj)
                    found.setdefault(("fires", shape, bits), []).append(dmg)
                elif b.name == "Grenade":
                    a = named(b)
                    e = EFFECT_WORDS.get(effect(a.get("effect")), "")
                    found.setdefault(("throws", "bombs", e), []).append(int(num(a.get("damage"), 0)))
            out = []
            for (verb, shape, extra), ds in sorted(found.items(), key=lambda kv: -max(kv[1])):
                ds = [x for x in ds if x]
                dmg = ("%d" % min(ds) if min(ds) == max(ds) else "%d-%d" % (min(ds), max(ds))) + " damage" if ds else ""
                bits = ", ".join(x for x in [dmg, extra] if x)
                out.append((verb, shape + (" (%s)" % bits if bits else "")))
            return out
        out["attacks"] = attacks(everything)
        if len(leaves) > 1:
            seen = set()
            for leaf, bs in zip(leaves, per_leaf):
                own = attacks(flatten(leaf.behaviors))
                sig = tuple(own)
                if own and sig not in seen:
                    seen.add(sig)
                    out["patterns"].append((pattern_name(leaf.name), own))
        # summons
        for b in everything:
            a = named(b)
            kids = []
            if b.name in ("TossObject", "TossObject2", "InvisiToss", "SpawnRing", "KeepMinions", "KeepChildren", "SpawnAt", "ColonyPairs"):
                kids = names(a.get("child"))
            elif b.name in ("Spawn", "Reproduce"):
                kids = names(a.get("children"))
            elif b.name in ("Transform",):
                kids = names(a.get("target"))
            for k in kids:
                o = self.d.objects.get(k)
                w = self.who(k)
                if o and o.get("enemy") and k != m and w != self.who(m) and self.shown(k) and w not in out["summons"]:
                    out["summons"].append(w)
        for b in everything:
            if b.name in SPECIAL:
                w = SPECIAL[b.name]
                if b.name == "ConditionAura":
                    e = EFFECT_WORDS.get(effect(named(b).get("effect")))
                    w = "has an aura that leaves you %s" % e if e else ""
                if w and w not in out["special"] and not (b.name == "Swirl" and out["move"] == "swirls round you"):
                    out["special"].append(w)
        return out

    @staticmethod
    def attack_words(atks, most=4):
        out = []
        for verb in ("fires", "throws"):
            these = [a for v, a in atks if v == verb][:most]
            if these:
                out.append(verb + " " + join(these))
        return out

    @staticmethod
    def sentence(p, subject="It", with_attacks=True, prev=None):
        """One phase in a sentence or two; after another, what changes."""
        parts = []
        if p["invuln"] == "invulnerable":
            parts.append("is invulnerable")
        if p["move"] and not (prev and prev["move"] == p["move"]):
            parts.append(p["move"])
        if with_attacks:
            old = set(prev["attacks"]) if prev else set()
            kept = [a for a in p["attacks"] if a in old]
            new = [a for a in p["attacks"] if a not in old]
            if prev and kept and len(kept) >= len(p["attacks"]) / 2.0:
                verbs = Describer.attack_words(new)
                parts.append("keeps up its attacks" + (", and now also " + join(verbs) if verbs else ""))
                if len(kept) < len(old):
                    parts[-1] += " (some stop)" if not verbs else ""
            else:
                parts += Describer.attack_words(p["attacks"])
        summons = [x for x in p["summons"] if not (prev and x in prev["summons"])]
        if summons:
            parts.append(("now summons " if prev else "summons ") + join(summons[:4]))
        parts += [x for x in p["special"][:3] if not (prev and x in prev["special"])]
        if p["invuln"] in ("invulnerable at times", "armored (double defense)"):
            parts.append("is " + p["invuln"])
        if not parts:
            return ""
        return "%s %s." % (subject, join(parts))

    def entry(self, tr):
        """How a phase starts, as a short title."""
        if tr is None:
            return "From the start"
        a = named(tr)
        n = tr.name
        if n == "PlayerWithinTransition":
            return "When you come within %g tiles" % num(a.get("dist"))
        if n in ("HpLessTransition", "HpLessOnceTransition"):
            if not isinstance(a.get("threshold"), (int, float)):
                return "Later in the fight"
            t = num(a.get("threshold"))
            if t >= 0.995:
                return "Once it's hit"
            return "Below %d%% health" % round(t * 100) if t <= 1 else "After taking %s damage" % "{:,}".format(int(t))
        if n == "EntityNotExistsTransition":
            return "Once %s is gone" % self.who(a.get("target")) if isinstance(a.get("target"), str) else "Then"
        if n == "EntitiesNotExistsTransition":
            ts = [self.who(t) for t in names(a.get("targets"))]
            ts = list(dict.fromkeys(ts))
            if len(ts) == 1:
                return "Once the %s are gone" % plural(ts[0])
            return ("Once %s are gone" % join(ts)) if ts else "Once its minions are gone"
        if n in ("GroupNotExistTransition", "GuestsGone"):
            return "Once its minions are gone"
        if n == "KilledSinceEntryTransition":
            return "After its minions fall"
        if n == "EntityExistsTransition":
            return "When %s appears" % self.who(a.get("target")) if isinstance(a.get("target"), str) else "Then"
        if n == "EntityHpLessTransition":
            return "When %s drops below %d%%" % (self.who(a.get("entity")), round(num(a.get("threshold")) * 100)) \
                if isinstance(a.get("entity"), str) else "Then"
        if n == "DamageTakenTransition":
            return "After taking %s damage" % "{:,}".format(int(num(a.get("damage"))))
        if n == "PlayerTextTransition":
            return "When someone speaks to it"
        if n == "OnParentDeathTransition":
            return "When its master dies"
        if n == "NoPlayerWithinTransition":
            return None  # going back to sleep: not a phase of the fight
        return "Then"

    def describe(self, m):
        if m in self._cache:
            return self._cache[m]
        res = {"line": "", "phases": [], "taunt": ""}
        blocks = self.d.inits.get(m)
        mach = None
        if blocks:
            try:
                mach = machine(blocks[0], m.startswith("Elder "))
            except Exception:
                mach = None
        if mach is None:
            self._cache[m] = res
            return res
        proj = self.shots(m)
        phases = []
        asleep = False
        for i, (tr, leaves) in enumerate(mach.phases()):
            title = self.entry(tr)
            if title is None:
                continue
            p = self.phase_words(m, leaves, proj)
            busy = p["attacks"] or p["summons"] or p["special"] or (p["move"] and p["invuln"] != "invulnerable")
            if not busy and not p["cue"]:
                # waiting (asleep, invulnerable): the fight starts with the next
                asleep = asleep or not phases
                continue
            many = len(p["patterns"]) > 1
            prev = phases[-1]["p"] if phases else None
            if many:
                split = [n.split() for n, _ in p["patterns"]]
                common = 0
                while all(len(w) > common + 1 and w[common] == split[0][common] for w in split):
                    common += 1
                if common:
                    p["patterns"] = [(" ".join(w[common:]), a) for w, (_, a) in zip(split, p["patterns"])]
            text = self.sentence(p, with_attacks=not many, prev=prev)
            if many and not text:
                text = "It goes through these attacks in turn."
            if not text:
                text = "Its attacks stay the same."
            if any(ph["title"] == title for ph in phases):
                continue  # the same again (a phase it loops back into)
            if asleep and not phases and title.startswith("When you come within"):
                title = "It wakes when you come within " + title[len("When you come within "):]
            phases.append({"title": title, "cue": p["cue"], "text": text,
                           "patterns": p["patterns"] if many else [], "p": p})
        taunt = self.first_taunt(mach)
        res["taunt"] = taunt
        res["phases"] = phases
        if phases:
            # the first phase that fights (a ship that only wanders at first, then fires)
            first = next((ph["p"] for ph in phases if ph["p"]["attacks"]), phases[0]["p"])
            bits = []
            if first["move"]:
                bits.append(first["move"])
            bits += self.attack_words(first["attacks"], 2)
            if first["summons"]:
                bits.append("summons " + join(first["summons"][:2]))
            bits += first["special"][:1]
            line = join(bits)
            line = (line[:1].upper() + line[1:] + ".") if line else ""
            if first["invuln"] == "invulnerable":
                line = ("Can't be hurt. " + line).strip()
            res["line"] = line
        self._cache[m] = res
        return res

    @staticmethod
    def first_taunt(mach):
        def walk(s):
            for b in s.behaviors:
                if isinstance(b, New) and b.name == "Taunt":
                    a = named(b)
                    texts = names(a.get("text"))
                    for t in texts:
                        if "{" not in t and 8 < len(t) < 140:
                            return t
            for c in s.states:
                r = walk(c)
                if r:
                    return r
            return ""
        return walk(mach.root)


HELPERS = re.compile(r"(?i)\b(spawner|marker|target|trigger|anchor|dummy|helper|invis|blank|projectile|missile|"
                     r"bullet|shot|spinner|vortex|warning|indicator|controller|effect|explosion|portal)\b")


def pattern_name(name):
    """A state's name as a pattern's: "X Missiles" -> "Missiles"; empty when it's only a label."""
    words = [w for w in re.sub(r"\d+$", "", name or "").split() if not (w.isupper() and len(w) <= 3)]
    n = " ".join(words).strip()
    if len(n) < 3 or re.match(r"(?i)^(state|s|phase|attack|start|idle|wait|transition|pattern|loop|go|begin|next)\b", n):
        return ""
    return n[:1].upper() + n[1:]


def _int(v):
    try:
        return int(float(v))
    except (TypeError, ValueError):
        return 0


# --- the way through a dungeon ----------------------------------------------------------------
def walk(data, world):
    """How far each object on a dungeon's map is from where players arrive, walking round walls:
    {"spots": {object id: [steps to each one]}, "far": steps to the furthest place reached}, or None."""
    import base64
    import json
    import zlib
    from collections import deque
    path = world.get("map")
    if not path:
        return None
    full = os.path.join(HERE, "..", "source", "Shared", "resources", "worlds", path.replace("/", os.sep))
    if not os.path.isfile(full):
        want = os.path.normcase(os.path.normpath(full))
        hits = [f for f in glob.glob(os.path.join(os.path.dirname(full), "*.jm")) if os.path.normcase(f) == want]
        if not hits:
            return None
        full = hits[0]
    try:
        jm = json.load(open(full, encoding="utf-8-sig"))
        raw = zlib.decompress(base64.b64decode(jm["data"]))
    except Exception:
        return None
    w, h = jm["width"], jm["height"]
    cells = [int.from_bytes(raw[i:i + 2], "big") for i in range(0, len(raw), 2)]
    if len(cells) < w * h:
        return None
    tiles = jm["dict"]

    def blocks(oid):
        el = data.elements.get(oid)
        if el is None:
            return False
        cls = (el.findtext("Class") or "").strip()
        return cls in ("Wall", "ConnectedWall", "CaveWall") or el.find("FullOccupy") is not None or (
            el.find("OccupySquare") is not None and el.find("Enemy") is None)

    floor, spawn, spots = set(), [], {}
    open_floor = set()
    for y in range(h):
        for x in range(w):
            t = tiles[cells[y * w + x]] if cells[y * w + x] < len(tiles) else {}
            ground = t.get("ground")
            if not ground or ground == "Empty":
                continue
            open_floor.add((x, y))
            objs = [o.get("id") for o in (t.get("objs") or []) if o.get("id")]
            if not any(blocks(o) for o in objs):
                floor.add((x, y))
            for o in objs:
                spots.setdefault(o, []).append((x, y))
            if any(r.get("id") == "Spawn" for r in (t.get("regions") or [])):
                spawn.append((x, y))
    if not spawn:
        return None

    def bfs(walkable):
        dist = {}
        q = deque()
        for s in spawn:
            dist[s] = 0
            q.append(s)
        while q:
            x, y = q.popleft()
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if (nx, ny) in walkable and (nx, ny) not in dist:
                    dist[(nx, ny)] = dist[(x, y)] + 1
                    q.append((nx, ny))
        return dist
    near = bfs(floor | set(spawn))
    anywhere = None
    out = {}
    for oid, where in spots.items():
        steps = []
        for p in where:
            # an enemy stands on its own tile: the nearest floor beside it
            best = min([near[q] for q in ((p[0] + dx, p[1] + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)) if q in near]
                       or [None], key=lambda v: 1e9 if v is None else v)
            if best is None:
                # behind a gate or a wall that opens: walking as if nothing stood in the way
                if anywhere is None:
                    anywhere = bfs(open_floor | set(spawn))
                best = anywhere.get(p)
            if best is not None:
                steps.append(best)
        if steps:
            out[oid] = steps
    far = max([max(v) for v in out.values()] or [0])
    return {"spots": out, "far": far}
