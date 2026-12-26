# -*- coding: utf-8 -*-
# Minimal ECMA-335 metadata reader: dumps TypeDef/Field/Property/Method signatures.
# Usage: python md_dump.py <assembly.dll> <out.txt> [name-filter-regex]
import struct, sys, re

class Reader:
    def __init__(self, data, pos=0):
        self.d = data; self.p = pos
    def u8(self):
        v = self.d[self.p]; self.p += 1; return v
    def u16(self):
        v = struct.unpack_from('<H', self.d, self.p)[0]; self.p += 2; return v
    def u32(self):
        v = struct.unpack_from('<I', self.d, self.p)[0]; self.p += 4; return v
    def raw(self, n):
        v = self.d[self.p:self.p+n]; self.p += n; return v
    def cint(self):
        b = self.u8()
        if b & 0x80 == 0: return b
        if b & 0xC0 == 0x80:
            return ((b & 0x3F) << 8) | self.u8()
        if b & 0xE0 == 0xC0:
            v = ((b & 0x1F) << 24) | (self.u8() << 16) | (self.u8() << 8) | self.u8(); return v
        raise ValueError('bad compressed int')

def load(path):
    d = open(path, 'rb').read()
    pe = struct.unpack_from('<I', d, 0x3C)[0]
    assert d[pe:pe+4] == b'PE\0\0'
    nsec = struct.unpack_from('<H', d, pe+6)[0]
    optsize = struct.unpack_from('<H', d, pe+20)[0]
    opt = pe+24
    magic = struct.unpack_from('<H', d, opt)[0]
    dd = opt + (96 if magic == 0x10b else 112)
    cli_rva, cli_size = struct.unpack_from('<II', d, dd + 14*8)
    secs = []
    so = opt + optsize
    for i in range(nsec):
        o = so + i*40
        vs, va, rs, pr = struct.unpack_from('<IIII', d, o+8)
        secs.append((va, max(vs, rs), pr))
    def rva2off(rva):
        for va, sz, pr in secs:
            if va <= rva < va + sz: return pr + (rva - va)
        raise ValueError('bad rva %x' % rva)
    cli = rva2off(cli_rva)
    md_rva, md_size = struct.unpack_from('<II', d, cli + 8)
    md = rva2off(md_rva)
    assert d[md:md+4] == b'BSJB', 'no metadata'
    vlen = struct.unpack_from('<I', d, md + 12)[0]
    p = md + 16 + vlen
    p += 2  # flags
    nstreams = struct.unpack_from('<H', d, p)[0]; p += 2
    streams = {}
    for _ in range(nstreams):
        off, size = struct.unpack_from('<II', d, p); p += 8
        end = d.index(b'\0', p)
        name = d[p:end].decode('ascii')
        p = (end + 4) & ~3
        streams[name] = (md + off, size)
    return d, streams

TABLES = {0:'Module',1:'TypeRef',2:'TypeDef',3:'FieldPtr',4:'Field',5:'MethodPtr',6:'MethodDef',7:'ParamPtr',8:'Param',
 9:'InterfaceImpl',10:'MemberRef',11:'Constant',12:'CustomAttribute',13:'FieldMarshal',14:'DeclSecurity',15:'ClassLayout',
 16:'FieldLayout',17:'StandAloneSig',18:'EventMap',19:'EventPtr',20:'Event',21:'PropertyMap',22:'PropertyPtr',23:'Property',
 24:'MethodSemantics',25:'MethodImpl',26:'ModuleRef',27:'TypeSpec',28:'ImplMap',29:'FieldRVA',30:'ENCLog',31:'ENCMap',
 32:'Assembly',33:'AssemblyProcessor',34:'AssemblyOS',35:'AssemblyRef',36:'AssemblyRefProcessor',37:'AssemblyRefOS',
 38:'File',39:'ExportedType',40:'ManifestResource',41:'NestedClass',42:'GenericParam',43:'MethodSpec',44:'GenericParamConstraint'}

class Meta:
    def __init__(self, path):
        self.d, st = load(path)
        self.strings = self._heap(st.get(b'#Strings', st.get('#Strings')) or st['#Strings'])
        self.blob = self._heap(st['#Blob'])
        tp, tsz = st.get('#~') or st['#-']
        r = Reader(self.d, tp)
        r.u32(); self.major = r.u8(); self.minor = r.u8(); self.heapsizes = r.u8(); r.u8()
        valid = struct.unpack_from('<Q', self.d, r.p)[0]; r.p += 8
        r.p += 8
        self.rows = [0]*64
        for i in range(64):
            if valid & (1 << i):
                self.rows[i] = r.u32()
        if self.heapsizes & 0x40:
            pass  # extra 4 bytes only for uncompressed streams
        strw = 4 if self.heapsizes & 1 else 2
        guidw = 4 if self.heapsizes & 2 else 2
        blobw = 4 if self.heapsizes & 4 else 2
        def idx(t):  # simple table index width
            return 4 if self.rows[t] > 0xFFFF else 2
        def cidx(tags):
            bits = tags[0]; tabs = tags[1]
            m = max(self.rows[t] for t in tabs)
            return 4 if m >= (1 << (16 - bits)) else 2
        TypeDefOrRef = (2, [2,1,27])
        HasConstant = (2, [4,8,23])
        HasCustomAttribute = (5, [6,4,1,2,8,9,10,0,14,23,20,17,26,27,32,35,38,39,40,42,44,43])
        HasFieldMarshal = (1, [4,8])
        HasDeclSecurity = (2, [2,6,32])
        MemberRefParent = (3, [2,1,26,6,27])
        HasSemantics = (1, [20,23])
        MethodDefOrRef = (1, [6,10])
        MemberForwarded = (1, [4,6])
        Implementation = (2, [38,35,39])
        CustomAttributeType = (3, [6,10])
        ResolutionScope = (2, [0,26,35,1])
        TypeOrMethodDef = (1, [2,6])
        self.tbl = {}
        self.tbl[0] = [('Generation',2),('Name',strw),('Mvid',guidw),('EncId',guidw),('EncBaseId',guidw)]
        self.tbl[1] = [('ResolutionScope',cidx(ResolutionScope)),('TypeName',strw),('TypeNamespace',strw)]
        self.tbl[2] = [('Flags',4),('TypeName',strw),('TypeNamespace',strw),('Extends',cidx(TypeDefOrRef)),('FieldList',idx(4)),('MethodList',idx(6))]
        self.tbl[3] = [('Field',idx(4))]
        self.tbl[4] = [('Flags',2),('Name',strw),('Signature',blobw)]
        self.tbl[5] = [('Method',idx(6))]
        self.tbl[6] = [('RVA',4),('ImplFlags',2),('Flags',2),('Name',strw),('Signature',blobw),('ParamList',idx(8))]
        self.tbl[7] = [('Param',idx(8))]
        self.tbl[8] = [('Flags',2),('Sequence',2),('Name',strw)]
        self.tbl[9] = [('Class',idx(2)),('Interface',cidx(TypeDefOrRef))]
        self.tbl[10] = [('Class',cidx(MemberRefParent)),('Name',strw),('Signature',blobw)]
        self.tbl[11] = [('Type',2),('Parent',cidx(HasConstant)),('Value',blobw)]
        self.tbl[12] = [('Parent',cidx(HasCustomAttribute)),('Type',cidx(CustomAttributeType)),('Value',blobw)]
        self.tbl[13] = [('Parent',cidx(HasFieldMarshal)),('NativeType',blobw)]
        self.tbl[14] = [('Action',2),('Parent',cidx(HasDeclSecurity)),('PermissionSet',blobw)]
        self.tbl[15] = [('PackingSize',2),('ClassSize',4),('Parent',idx(2))]
        self.tbl[16] = [('Offset',4),('Field',idx(4))]
        self.tbl[17] = [('Signature',blobw)]
        self.tbl[18] = [('Parent',idx(2)),('EventList',idx(20))]
        self.tbl[19] = [('Event',idx(20))]
        self.tbl[20] = [('EventFlags',2),('Name',strw),('EventType',cidx(TypeDefOrRef))]
        self.tbl[21] = [('Parent',idx(2)),('PropertyList',idx(23))]
        self.tbl[22] = [('Property',idx(23))]
        self.tbl[23] = [('Flags',2),('Name',strw),('Type',blobw)]
        self.tbl[24] = [('Semantics',2),('Method',idx(6)),('Association',cidx(HasSemantics))]
        self.tbl[25] = [('Class',idx(2)),('MethodBody',cidx(MethodDefOrRef)),('MethodDeclaration',cidx(MethodDefOrRef))]
        self.tbl[26] = [('Name',strw)]
        self.tbl[27] = [('Signature',blobw)]
        self.tbl[28] = [('MappingFlags',2),('MemberForwarded',cidx(MemberForwarded)),('ImportName',strw),('ImportScope',idx(26))]
        self.tbl[29] = [('RVA',4),('Field',idx(4))]
        self.tbl[30] = [('Token',4),('FuncCode',4)]
        self.tbl[31] = [('Token',4)]
        self.tbl[32] = [('HashAlgId',4),('Major',2),('Minor',2),('Build',2),('Rev',2),('Flags',4),('PublicKey',blobw),('Name',strw),('Culture',strw)]
        self.tbl[33] = [('Processor',4)]
        self.tbl[34] = [('OSPlatformID',4),('OSMajor',4),('OSMinor',4)]
        self.tbl[35] = [('Major',2),('Minor',2),('Build',2),('Rev',2),('Flags',4),('PublicKeyOrToken',blobw),('Name',strw),('Culture',strw),('HashValue',blobw)]
        self.tbl[36] = [('Processor',4),('AssemblyRef',idx(35))]
        self.tbl[37] = [('OSPlatformID',4),('OSMajor',4),('OSMinor',4),('AssemblyRef',idx(35))]
        self.tbl[38] = [('Flags',4),('Name',strw),('HashValue',blobw)]
        self.tbl[39] = [('Flags',4),('TypeDefId',4),('TypeName',strw),('TypeNamespace',strw),('Implementation',cidx(Implementation))]
        self.tbl[40] = [('Offset',4),('Flags',4),('Name',strw),('Implementation',cidx(Implementation))]
        self.tbl[41] = [('NestedClass',idx(2)),('EnclosingClass',idx(2))]
        self.tbl[42] = [('Number',2),('Flags',2),('Owner',cidx(TypeOrMethodDef)),('Name',strw)]
        self.tbl[43] = [('Method',cidx(MethodDefOrRef)),('Instantiation',blobw)]
        self.tbl[44] = [('Owner',idx(42)),('Constraint',cidx(TypeDefOrRef))]
        self.data = {}
        for t in range(0, 45):
            n = self.rows[t]
            if n == 0: continue
            cols = self.tbl.get(t)
            if cols is None:
                raise SystemExit('unknown non-empty table %d (%s) rows=%d' % (t, TABLES.get(t, '?'), n))
            rs = 0
            for _, w in cols: rs += w
            rows = []
            for i in range(n):
                off = r.p
                row = {}
                for cn, w in cols:
                    if w == 2: row[cn] = struct.unpack_from('<H', self.d, off)[0]
                    elif w == 4: row[cn] = struct.unpack_from('<I', self.d, off)[0]
                    else:
                        raw = self.d[off:off+w]; row[cn] = raw[0] if w == 1 else raw
                    off += w
                rows.append(row)
                r.p += rs
            self.data[t] = rows
        self._nested = {}
        self._nested_name = {}
        for r_ in self.data.get(41, []):
            self._nested[r_['NestedClass']] = r_['EnclosingClass']
        self._build_names()

    def _heap(self, st):
        off, size = st
        return self.d[off:off+size]

    def s(self, i):
        end = self.strings.index(b'\0', i)
        return self.strings[i:end].decode('utf-8', 'replace')

    def b(self, i):
        b = self.blob[i]
        if b & 0x80 == 0: return self.blob[i+1:i+1+b]
        if b & 0xC0 == 0x80:
            n = ((b & 0x3F) << 8) | self.blob[i+1]; return self.blob[i+2:i+2+n]
        n = ((b & 0x1F) << 24) | (self.blob[i+1] << 16) | (self.blob[i+2] << 8) | self.blob[i+3]
        return self.blob[i+4:i+4+n]

    def _build_names(self):
        self.td = self.data.get(2, [])
        self.tr = self.data.get(1, [])
        self.ts = self.data.get(27, [])
        self.full = {}
        for i in range(1, len(self.td)+1):
            self.full[i] = self._td_name(i, set())

    def _td_name(self, i, seen):
        if i in seen: return '?'
        seen = seen | {i}
        r_ = self.td[i-1]
        n = self.s(r_['TypeName']); ns = self.s(r_['TypeNamespace'])
        if i in self._nested:
            # nested types usually have empty namespace; keep simple name for display, full name with '+'
            return self._td_name(self._nested[i], seen) + '+' + n
        return (ns + '.' + n) if ns else n

    def short(self, i):
        r_ = self.td[i-1]; n = self.s(r_['TypeName'])
        if i in self._nested: return self._td_name(self._nested[i], set()) + '+' + n
        return n

    def resolve_tdor(self, val):
        tag = val & 3; row = val >> 2
        if tag == 0 and row:
            return self._td_name(row, set())
        if tag == 1 and row:
            r_ = self.tr[row-1]; n = self.s(r_['TypeName']); ns = self.s(r_['TypeNamespace'])
            return (ns + '.' + n) if ns else n
        if tag == 2 and row:
            sig = self.b(self.ts[row-1]['Signature'])
            return self.dec_type(sig, 0)[0]
        return '?'

    def dec_type(self, sig, p):
        et = sig[p]; p += 1
        prim = {1:'void',2:'bool',3:'char',4:'sbyte',5:'byte',6:'short',7:'ushort',8:'int',9:'uint',10:'long',11:'ulong',
                12:'float',13:'double',14:'string',0x16:'TypedReference',0x18:'IntPtr',0x19:'UIntPtr',0x1C:'object'}
        if et in prim: return prim[et], p
        if et == 0x0F: t, p = self.dec_type(sig, p); return t + '*', p
        if et == 0x10: t, p = self.dec_type(sig, p); return t + '&', p
        if et == 0x1D: t, p = self.dec_type(sig, p); return t + '[]', p
        if et == 0x14:
            t, p = self.dec_type(sig, p); rank = sig[p]; p += 1
            n = sig[p]; p += 1 + n*0
            # skip sizes & loBounds encoded as compressed ints
            ns = sig[p]; p += 1
            for _ in range(ns): _, p = self._cint(sig, p)
            nl = sig[p]; p += 1
            for _ in range(nl): _, p = self._cint(sig, p)
            return '%s[%s]' % (t, ',' * (rank-1)), p
        if et in (0x11, 0x12):
            # TypeDefOrRef coded index (possibly compressed)
            v, p = self._cint(sig, p)
            return self.resolve_tdor(v), p
        if et == 0x13:
            n, p = self._cint(sig, p); return '!' + str(n), p
        if et == 0x1E:
            n, p = self._cint(sig, p); return '!!' + str(n), p
        if et == 0x15:
            kind = sig[p]; p += 1
            v, p = self._cint(sig, p)
            name = self.resolve_tdor(v)
            cnt, p = self._cint(sig, p)
            args = []
            for _ in range(cnt):
                t, p = self.dec_type(sig, p); args.append(t)
            return '%s<%s>' % (name, ', '.join(args)), p
        if et in (0x1F, 0x20):
            v, p = self._cint(sig, p)
            return self.dec_type(sig, p)
        if et == 0x45:
            return self.dec_type(sig, p)
        if et == 0x41:
            return self.dec_type(sig, p)
        return '<et:%02x>' % et, p

    def _cint(self, sig, p):
        b = sig[p]; p += 1
        if b & 0x80 == 0: return b, p
        if b & 0xC0 == 0x80:
            return ((b & 0x3F) << 8) | sig[p], p+1
        return ((b & 0x1F) << 24) | (sig[p] << 16) | (sig[p+1] << 8) | sig[p+2], p+3

    def field_sig(self, blobidx):
        sig = self.b(blobidx)
        if not sig or sig[0] != 6: return '?'
        return self.dec_type(sig, 1)[0]

    def method_sig(self, blobidx):
        sig = self.b(blobidx)
        p = 1
        cc = sig[0]
        if cc & 0x10:  # generic
            _, p = self._cint(sig, p)
        nparams, p = self._cint(sig, p)
        ret, p = self.dec_type(sig, p)
        params = []
        for _ in range(nparams):
            t, p = self.dec_type(sig, p); params.append(t)
        stat = '' if (cc & 0x20) else 'static '
        return stat + ret, params

    def prop_sig(self, blobidx):
        sig = self.b(blobidx)
        p = 1
        cc = sig[0]
        if cc & 0x08 == 0: return '?', []
        nparams, p = self._cint(sig, p)
        ret, p = self.dec_type(sig, p)
        params = []
        for _ in range(nparams):
            t, p = self.dec_type(sig, p); params.append(t)
        return ret, params

    def dump(self, pattern=None, out=sys.stdout, include_objects=False):
        rx = re.compile(pattern) if pattern else None
        td = self.td; fd = self.data.get(4, []); md = self.data.get(6, []); pd = self.data.get(8, [])
        pm = self.data.get(21, []); pr = self.data.get(23, [])
        prop_of = {}
        for i, r_ in enumerate(pm):
            start = r_['PropertyList']; end = pm[i+1]['PropertyList'] if i+1 < len(pm) else len(pr)+1
            for k in range(start, end): prop_of.setdefault(k, i+1)  # prop row -> typedef row (in order)
        # better: map by parent typedef row stored as index i+1
        props_by_type = {}
        for i, r_ in enumerate(pm):
            start = r_['PropertyList']; end = pm[i+1]['PropertyList'] if i+1 < len(pm) else len(pr)+1
            for k in range(start, end): props_by_type.setdefault(i+1, []).append(pr[k-1])
        for ti, r_ in enumerate(td, 1):
            name = self.s(r_['TypeName']); ns = self.s(r_['TypeNamespace'])
            full = self.full.get(ti, name)
            if rx and not rx.search(full) and not rx.search(name): continue
            base = ''
            if r_['Extends']:
                base = self.resolve_tdor(r_['Extends'])
            out.write('### %s : %s%s\n' % (full, base, ' [interface]' if (r_['Flags'] & 0x20) and not (r_['Flags'] & 0x80) else ''))
            f0 = r_['FieldList']; f1 = td[ti]['FieldList'] if ti < len(td) else len(fd)+1
            m0 = r_['MethodList']; m1 = td[ti]['MethodList'] if ti < len(td) else len(md)+1
            for fi in range(f0, f1):
                fr = fd[fi-1]
                try: ft = self.field_sig(fr['Signature'])
                except Exception as e: ft = '<err %s>' % e
                fl=fr['Flags']; acc={1:'private',2:'private',3:'internal',4:'protected',5:'protected',6:'public'}.get(fl&7,'?'); sk='static ' if fl&0x10 else ''
                out.write('  F %s%s %s %s\n' % (acc, (' '+sk.strip()) if sk else '', ft, self.s(fr['Name'])))
            for p_ in props_by_type.get(ti, []):
                try: pt, pps = self.prop_sig(p_['Type'])
                except Exception as e: pt, pps = '<err %s>' % e, []
                out.write('  P %s %s%s\n' % (pt, self.s(p_['Name']), ('(' + ', '.join(pps) + ')') if pps else ''))
            for mi in range(m0, m1):
                mr = md[mi-1]
                try:
                    stat, params = self.method_sig(mr['Signature'])
                except Exception as e:
                    stat, params = '<err %s>' % e, []
                pn0 = mr['ParamList']; pn1 = md[mi]['ParamList'] if mi < len(md) else len(pd)+1
                names = {}
                for pi in range(pn0, pn1):
                    pr_ = pd[pi-1]
                    if 1 <= pr_['Sequence']: names[pr_['Sequence']-1] = self.s(pr_['Name'])
                sig = ', '.join('%s %s' % (params[k], names.get(k, 'p%d' % k)) for k in range(len(params)))
                fl=mr['Flags']; acc={1:'private',2:'private',3:'internal',4:'protected',5:'protected',6:'public'}.get(fl&7,'?'); sk='static ' if fl&0x10 else ''
                out.write('  M %s %s%s(%s)\n' % (acc, sk, self.s(mr['Name']), sig))

if __name__ == '__main__':
    asm = sys.argv[1]; outpath = sys.argv[2]
    pat = sys.argv[3] if len(sys.argv) > 3 else None
    m = Meta(asm)
    with open(outpath, 'w', encoding='utf-8') as f:
        m.dump(pat, f)
        f.write('\n# rows: ' + ', '.join('%s=%d' % (TABLES.get(t, str(t)), m.rows[t]) for t in range(45) if m.rows[t]) + '\n')
    print('written', outpath)
