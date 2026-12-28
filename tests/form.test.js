const test = require("node:test");
const assert = require("node:assert/strict");
const vm = require("node:vm");
const source = require("node:fs").readFileSync("Dataverse Logic Studio/FormLibrary.js", "utf8");
const DLS = vm.runInNewContext(source + "\nDLS");

function bind(context) {
    return DLS.bind({ getFormContext: () => context });
}

test("all editor examples point to callable library methods", () => {
    const form = bind({ data: {}, ui: {} });
    const examples = [...source.matchAll(/\/\/ form\.([\w.]+)\(/g)];
    assert.ok(examples.length >= 35);
    for (const [, path] of examples) {
        assert.equal(typeof path.split(".").reduce((o, key) => o[key], form), "function", path);
    }
});

test("visibility and disabling apply to every bound control", () => {
    const controls = [1, 2].map(() => ({
        setVisible(value) { this.visible = value; },
        setDisabled(value) { this.disabled = value; }
    }));
    const field = { controls: { get: () => controls } };
    const { ui } = bind({ getAttribute: () => field });
    ui.controls.hide("name");
    ui.controls.disable("name");
    assert.ok(controls.every(c => c.visible === false && c.disabled === true));
    ui.controls.show("name");
    ui.controls.enable("name");
    assert.ok(controls.every(c => c.visible === true && c.disabled === false));
});

test("section visibility and missing optional form components", () => {
    const section = { setVisible(value) { this.visible = value; } };
    const tab = { sections: { get: key => key === "address" ? section : null } };
    const { ui, data } = bind({ ui: { tabs: { get: key => key === "details" ? tab : null } }, data: {} });
    ui.tabs.sections.hide("details", "address");
    assert.equal(section.visible, false);
    ui.tabs.sections.show("details", "address");
    assert.equal(section.visible, true);
    ui.tabs.sections.hide("missing", "address");
    ui.quickForms.refresh("missing");
    assert.equal(data.process.steps().length, 0);
});

test("setting a value fires change only when requested", () => {
    let changes = 0;
    const field = {
        setValue(value) { this.value = value; },
        getValue() { return this.value; },
        fireOnChange() { changes++; }
    };
    const attributes = bind({ getAttribute: () => field }).data.entity.attributes;
    attributes.set("name", "Example");
    assert.equal(attributes.value("name"), "Example");
    assert.equal(changes, 0);
    attributes.set("name", "Updated", true);
    attributes.clear("name");
    assert.equal(attributes.value("name"), null);
    assert.equal(changes, 1);
});
