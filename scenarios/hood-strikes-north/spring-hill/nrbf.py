"""Read .NET NRBF as inert records; edit fixed-width primitive fields only.

No CLR types are loaded or executed. Original record IDs, metadata and byte
layout are retained. This intentionally rejects unsupported record kinds.
"""
import math
import re
import struct


class Ref:
    def __init__(self, ident):
        self.ident = ident


class Nulls:
    def __init__(self, count):
        self.count = count


class Document:
    FORMATS = {1: '?', 2: 'B', 6: 'd', 7: 'h', 8: 'i', 9: 'q',
               10: 'b', 11: 'f', 12: 'q', 13: 'Q', 14: 'H', 15: 'I', 16: 'Q'}

    def __init__(self, data):
        self.data = bytes(data)
        self.pos = 0
        self.objects = {}
        self.schemas = {}
        self.locations = {}
        self.libraries = {}
        if self.byte() != 0:
            raise ValueError('Missing NRBF header')
        self.root_id, _, major, minor = self.unpack('iiii')
        if (major, minor) != (1, 0):
            raise ValueError('Unsupported NRBF version')
        while True:
            if self.pos >= len(self.data):
                raise ValueError('Missing MessageEnd')
            if self.data[self.pos] == 11:
                self.pos += 1
                break
            self.record()
        if self.pos != len(self.data):
            raise ValueError('Trailing bytes after MessageEnd')
        if self.root_id not in self.objects:
            raise ValueError('Root object is missing')
        self.root = Ref(self.root_id)

    def take(self, size):
        if size < 0 or self.pos + size > len(self.data):
            raise ValueError('Truncated NRBF data')
        value = self.data[self.pos:self.pos + size]
        self.pos += size
        return value

    def unpack(self, fmt):
        try:
            return struct.unpack('<' + fmt, self.take(struct.calcsize('<' + fmt)))
        except struct.error as e:
            raise ValueError(str(e)) from e

    def byte(self):
        return self.unpack('B')[0]

    def integer(self):
        return self.unpack('i')[0]

    def count(self):
        n = self.integer()
        if not 0 <= n <= 10_000_000:
            raise ValueError('Invalid collection count')
        return n

    def string(self):
        size = 0
        for shift in range(0, 35, 7):
            b = self.byte()
            size |= (b & 127) << shift
            if not b & 128:
                try:
                    return self.take(size).decode('utf-8')
                except UnicodeDecodeError as e:
                    raise ValueError('Invalid UTF-8') from e
        raise ValueError('Invalid string length')

    def primitive(self, kind):
        if kind in self.FORMATS:
            return self.unpack(self.FORMATS[kind])[0]
        if kind in (5, 18):
            return self.string()
        if kind == 17:
            return None
        if kind == 3:
            b = self.take(1)
            size = 1 if b[0] < 128 else 2 if b[0] < 224 else 3 if b[0] < 240 else 4
            return (b + self.take(size - 1)).decode('utf-8')
        raise ValueError('Unsupported primitive %s' % kind)

    def extra(self, kind):
        if kind in (0, 7):
            return self.byte()
        if kind == 3:
            return self.string()
        if kind == 4:
            return (self.string(), self.integer())
        if kind in (1, 2, 5, 6):
            return None
        raise ValueError('Unsupported binary type %s' % kind)

    def values(self, size, kind=2, info=None):
        items = []
        while len(items) < size:
            item = self.primitive(info) if kind == 0 else self.record()
            if isinstance(item, Nulls):
                if item.count <= 0 or len(items) + item.count > size:
                    raise ValueError('Invalid null run')
                items.extend([None] * item.count)
            else:
                items.append(item)
        return items

    def class_values(self, ident, schema):
        name, names, kinds, infos = schema
        obj = {'class': name, 'fields': {}}
        self.objects[ident] = obj
        for field, kind, info in zip(names, kinds, infos):
            if kind == 0:
                start = self.pos
                value = self.primitive(info)
                if info in self.FORMATS:
                    self.locations[ident, field] = (start, self.FORMATS[info])
            else:
                value = self.record()
            obj['fields'][field] = value
        return Ref(ident)

    def record(self):
        tag = self.byte()
        # Library declarations can precede the value of an object member.
        while tag == 12:
            ident = self.integer()
            self.libraries[ident] = self.string()
            tag = self.byte()
        if tag == 1:
            ident, schema = self.unpack('ii')
            if schema not in self.schemas:
                raise ValueError('Unknown class metadata')
            return self.class_values(ident, self.schemas[schema])
        if tag in (2, 3, 4, 5):
            ident = self.integer()
            name = self.string()
            count = self.count()
            names = [self.string() for _ in range(count)]
            kinds = [self.byte() for _ in names] if tag in (4, 5) else [2] * count
            infos = [self.extra(k) for k in kinds]
            if tag in (3, 5):
                self.integer()
            schema = (name, names, kinds, infos)
            self.schemas[ident] = schema
            return self.class_values(ident, schema)
        if tag == 6:
            ident = self.integer()
            self.objects[ident] = self.string()
            return Ref(ident)
        if tag == 7:
            ident = self.integer()
            shape_kind, rank = self.byte(), self.count()
            lengths = [self.count() for _ in range(rank)]
            if shape_kind in (3, 4, 5):
                [self.integer() for _ in lengths]
            kind = self.byte()
            info = self.extra(kind)
            size = math.prod(lengths)
            if size > 10_000_000:
                raise ValueError('Array is too large')
            self.objects[ident] = self.values(size, kind, info)
            return Ref(ident)
        if tag == 8:
            return self.primitive(self.byte())
        if tag == 9:
            return Ref(self.integer())
        if tag == 10:
            return None
        if tag == 13:
            return Nulls(self.byte())
        if tag == 14:
            return Nulls(self.count())
        if tag in (15, 16, 17):
            ident, size = self.integer(), self.count()
            kind = self.byte() if tag == 15 else None
            self.objects[ident] = self.values(size, 0 if tag == 15 else 2, kind)
            return Ref(ident)
        raise ValueError('Unsupported record %s at byte %s' % (tag, self.pos - 1))

    def deref(self, value):
        while isinstance(value, Ref):
            if value.ident not in self.objects:
                raise ValueError('Unresolved object reference %s' % value.ident)
            value = self.objects[value.ident]
        return value

    def resolve(self, value, seen=None):
        seen = set() if seen is None else seen
        if isinstance(value, Ref):
            if value.ident in seen:
                return {'$ref': value.ident}
            seen = seen | {value.ident}
            value = self.deref(value)
        if isinstance(value, list):
            return [self.resolve(v, seen) for v in value]
        if isinstance(value, dict):
            return {k: self.resolve(v, seen) for k, v in value.items()}
        return value

    @staticmethod
    def clean(name):
        match = re.fullmatch(r'<(.+)>k__BackingField', name)
        return match[1] if match else name

    def fields(self, ident):
        obj = self.objects[ident]
        return {self.clean(k): self.resolve(v) for k, v in obj['fields'].items()}

    def instances(self, name):
        return [(i, self.fields(i)) for i, o in self.objects.items()
                if isinstance(o, dict) and o.get('class') == name]

    def patch(self, changes):
        data = bytearray(self.data)
        for (ident, field), value in changes.items():
            raw_field = next((f for i, f in self.locations if i == ident and self.clean(f) == field), None)
            if raw_field is None:
                raise ValueError('Field is not an editable primitive: %s/%s' % (ident, field))
            start, fmt = self.locations[ident, raw_field]
            packed = struct.pack('<' + fmt, value)
            data[start:start + len(packed)] = packed
        return bytes(data)
