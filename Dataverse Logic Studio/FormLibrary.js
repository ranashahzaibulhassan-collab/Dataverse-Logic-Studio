// Register DLS.onLoad for OnLoad and pass execution context.
// Replace example names with your form names and uncomment the actions you need.
var DLS = {
    onLoad(executionContext) {
        const form = DLS.bind(executionContext);

        // form.ui.controls.hide("telephone1");
        // form.ui.controls.show("telephone1");
        // form.ui.controls.disable("emailaddress1");
        // form.ui.controls.enable("emailaddress1");
        // form.ui.controls.focus("name");
        // form.ui.controls.label("name", "Company");
        // form.ui.controls.notify("name", "Check company name", "check");
        // form.ui.controls.clearNotification("name", "check");
        // form.ui.tabs.hide("details");
        // form.ui.tabs.show("details");
        // form.ui.tabs.expand("details");
        // form.ui.tabs.collapse("details");
        // form.ui.tabs.sections.hide("details", "address");
        // form.ui.tabs.sections.show("details", "address");
        // form.ui.tabs.sections.controls("details", "address");
        // form.ui.navigation.items.hide("navContacts");
        // form.ui.navigation.items.show("navContacts");
        // form.ui.quickForms.hide("contactCard");
        // form.ui.quickForms.show("contactCard");
        // form.ui.quickForms.refresh("contactCard");
        // form.ui.formSelector.items();
        // form.ui.formSelector.navigate("form-guid");
        // form.ui.process.show();
        // form.ui.process.hide();
        // form.ui.notify("Review the details", "INFO", "review");
        // form.ui.clearNotification("review");

        // form.data.attributes.get("parameter");
        // form.data.entity.id();
        // form.data.entity.name();
        // form.data.entity.isDirty();
        // form.data.entity.attributes.controls("name");
        // form.data.entity.attributes.value("name");
        // form.data.entity.attributes.set("name", "Example", true);
        // form.data.entity.attributes.clear("telephone1");
        // form.data.entity.attributes.required("name", "required");
        // form.data.entity.attributes.onChange("name", DLS.onChange);
        // form.data.process.activeStage();
        // form.data.process.stages();
        // form.data.process.steps();
    },

    onChange(executionContext) {
        const form = DLS.bind(executionContext);
        // form.ui.controls.visible("telephone1", !!form.data.entity.attributes.value("name"));
    },

    bind(executionContext) {
        const formContext = executionContext.getFormContext();
        const { data, ui } = formContext;
        const attribute = name => formContext.getAttribute(name);
        const controls = name => {
            const field = attribute(name);
            return field ? field.controls.get() : [formContext.getControl(name)].filter(Boolean);
        };
        const each = (name, action) => controls(name).forEach(action);
        const visible = (name, state) => each(name, c => c.setVisible?.(state));
        const visibility = find => ({
            show: (...keys) => find(...keys)?.setVisible(true),
            hide: (...keys) => find(...keys)?.setVisible(false)
        });
        const tab = name => ui.tabs.get(name);
        const section = (name, key) => tab(name)?.sections.get(key);
        const quick = name => ui.quickForms?.get(name);
        const forms = () => ui.formSelector?.items?.get() ?? [];
        const activeStage = () => data.process?.getActiveStage();

        return {
            data: {
                attributes: { get: name => data.attributes?.get(name) },
                entity: {
                    id: () => data.entity.getId(),
                    name: () => data.entity.getEntityName(),
                    isDirty: () => data.entity.getIsDirty(),
                    attributes: {
                        controls,
                        value: name => attribute(name)?.getValue(),
                        set(name, value, fireChange = false) {
                            const field = attribute(name);
                            field?.setValue(value);
                            if (fireChange) field?.fireOnChange();
                        },
                        clear: name => attribute(name)?.setValue(null),
                        required: (name, level) => attribute(name)?.setRequiredLevel(level),
                        onChange(name, handler) {
                            const field = attribute(name);
                            field?.removeOnChange(handler);
                            field?.addOnChange(handler);
                        }
                    }
                },
                process: {
                    activeStage,
                    stages: () => data.process?.getActiveProcess()?.getStages().get() ?? [],
                    steps: (stage = activeStage()) => stage?.getSteps().get() ?? []
                }
            },
            ui: {
                controls: {
                    visible,
                    show: name => visible(name, true),
                    hide: name => visible(name, false),
                    disable: name => each(name, c => c.setDisabled?.(true)),
                    enable: name => each(name, c => c.setDisabled?.(false)),
                    focus: name => controls(name)[0]?.setFocus?.(),
                    label: (name, text) => each(name, c => c.setLabel?.(text)),
                    notify: (name, text, id) => each(name, c => c.setNotification?.(text, id)),
                    clearNotification: (name, id) => each(name, c => c.clearNotification?.(id))
                },
                tabs: {
                    ...visibility(tab),
                    expand: name => tab(name)?.setDisplayState("expanded"),
                    collapse: name => tab(name)?.setDisplayState("collapsed"),
                    sections: {
                        ...visibility(section),
                        controls: (name, key) => section(name, key)?.controls.get() ?? []
                    }
                },
                navigation: { items: visibility(name => ui.navigation?.items.get(name)) },
                quickForms: { ...visibility(quick), refresh: name => quick(name)?.refresh() },
                formSelector: {
                    items: forms,
                    navigate: id => forms().find(item => item.getId() === id)?.navigate()
                },
                process: visibility(() => ui.process),
                notify: (text, level, id) => ui.setFormNotification(text, level, id),
                clearNotification: id => ui.clearFormNotification(id)
            }
        };
    }
};
