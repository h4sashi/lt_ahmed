"""Unity YAML field helpers accepting both `key:` and `key: value` formatting."""
import re


def pattern(name):
    return re.compile(r'^  ' + re.escape(name) + r':[ \t]*.*?(?=^  [A-Za-z_]|\Z)', re.M | re.S)


def field(text, name):
    match = pattern(name).search(text)
    return match[0].split(':', 1)[1].lstrip(' \t').rstrip('\n') if match else None


def set_field(text, name, value):
    regex = pattern(name)
    replacement = '  ' + name + ':' + ('' if not value or value.startswith('\n') else ' ') + value + '\n'
    seen = False
    def replace(match):
        nonlocal seen
        if seen: return ''
        seen = True
        return replacement
    result = regex.sub(replace, text)
    return result if seen else text.rstrip('\n') + '\n' + replacement
