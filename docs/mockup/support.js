// Lets the mockup pages (*.dc.html) in this folder open directly in a browser.
//
// The pages come from a Claude design canvas, which renders them with its own runtime. This file
// is a small stand-in written for this repository. It covers only what these pages use:
//   <x-dc> … </x-dc>                    the page's template
//   <helmet> … </helmet>                the page's styles, moved into <head>
//   <sc-for list="{{a.b}}" as="x">      repeats its content for each item of the list
//   <sc-if value="{{a.b}}">             keeps its content when the value is truthy
//   {{a.b}}                             in text and attribute values
//   onClick="{{a.b}}"                   binds a click handler
//   <script type="text/x-dc">           class Component extends DCLogic { renderVals() { … } },
//                                       with this.state and this.setState() re-rendering the page
(function () {
    'use strict';

    const whole = /^\s*\{\{([^}]*)\}\}\s*$/;
    const anywhere = /\{\{([^}]*)\}\}/g;
    let template = null;
    let host = null;
    let component = null;

    class DCLogic {
        constructor() {
            this.state = {};
        }

        setState(change) {
            Object.assign(this.state, change);
            render();
        }
    }
    window.DCLogic = DCLogic;

    function lookup(path, scope) {
        return path.trim().split('.').reduce((value, key) => (value == null ? undefined : value[key]), scope);
    }

    function fill(text, scope) {
        return text.replace(anywhere, (_, path) => {
            const value = lookup(path, scope);
            return value == null ? '' : String(value);
        });
    }

    function expression(node, attribute) {
        const match = (node.getAttribute(attribute) || '').match(whole);
        return match ? match[1] : '';
    }

    function renderChildren(node, scope, parent) {
        node.childNodes.forEach(child => renderNode(child, scope, parent));
    }

    function renderNode(node, scope, parent) {
        if (node.nodeType === Node.TEXT_NODE) {
            parent.appendChild(document.createTextNode(fill(node.nodeValue, scope)));
            return;
        }
        if (node.nodeType !== Node.ELEMENT_NODE) {
            return;
        }

        const tag = node.localName;
        if (tag === 'sc-for') {
            const name = node.getAttribute('as');
            for (const item of lookup(expression(node, 'list'), scope) || []) {
                const inner = Object.create(scope);
                inner[name] = item;
                renderChildren(node, inner, parent);
            }
            return;
        }
        if (tag === 'sc-if') {
            if (lookup(expression(node, 'value'), scope)) {
                renderChildren(node, scope, parent);
            }
            return;
        }

        const element = document.createElementNS(node.namespaceURI, node.localName);
        for (const attribute of node.attributes) {
            const match = attribute.value.match(whole);
            const value = match ? lookup(match[1], scope) : undefined;
            if (attribute.name.startsWith('hint-')) {
                continue;
            }
            if (attribute.name === 'onclick' && typeof value === 'function') {
                element.addEventListener('click', value);
            } else {
                element.setAttribute(attribute.name, fill(attribute.value, scope));
            }
        }
        renderChildren(node, scope, element);
        parent.appendChild(element);
    }

    function render() {
        const scope = Object.assign(Object.create(null), component.renderVals());
        const page = document.createDocumentFragment();
        renderChildren(template, scope, page);
        host.replaceChildren(page);
    }

    document.addEventListener('DOMContentLoaded', () => {
        template = document.querySelector('x-dc');
        const script = document.querySelector('script[type="text/x-dc"]');
        if (!template || !script) {
            return;
        }

        const helmet = template.querySelector('helmet');
        if (helmet) {
            document.head.append(...helmet.childNodes);
            helmet.remove();
        }
        host = document.createElement('div');
        template.replaceWith(host);

        const Component = new Function('DCLogic', `${script.textContent}\nreturn Component;`)(DCLogic);
        component = new Component();
        render();
    });
})();
