import xml.etree.ElementTree as E
for c in E.parse('Logs/tests.xml').iter('test-case'):
    print(c.get('result'), c.get('name'), c.get('duration')[:6] + 's')
    for tag in ('message', 'stack-trace'):
        m = c.find('.//failure/' + tag)
        if m is not None and m.text: print('   ', m.text.strip()[:500])
