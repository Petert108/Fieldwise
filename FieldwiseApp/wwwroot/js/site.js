const form = document.getElementById("city-search-form");

if (form) {
    const searchInput = document.getElementById("search-input");
    const suggestions = document.getElementById("suggestions");
    const searchMessage = document.getElementById("search-message");
    const selectedCity = document.getElementById("selected-city");
    const selectedCityText = document.getElementById("selected-city-text");
    const submitButton = document.getElementById("submit-button");
    const submitText = document.getElementById("submit-text");
    const submitHint = document.getElementById("submit-hint");
    const cityName = document.getElementById("city-name");
    const cityCountry = document.getElementById("city-country");
    const cityState = document.getElementById("city-state");
    const cityLatitude = document.getElementById("city-latitude");
    const cityLongitude = document.getElementById("city-longitude");
    const suggestionsUrl = form.dataset.suggestionsUrl;
    let debounceTimeout;
    let requestController;
    let slowRequestTimer;

    function clearSuggestions() {
        suggestions.replaceChildren();
    }

    function setCity(city) {
        cityName.value = city?.name ?? "";
        cityCountry.value = city?.country ?? "";
        cityState.value = city?.stateOrRegion ?? "";
        // String() always uses a dot as decimal separator (55.78), which is what
        // [FromQuery] in the controller expects, whatever language the server runs in.
        cityLatitude.value = city ? String(city.latitude) : "";
        cityLongitude.value = city ? String(city.longitude) : "";

        const label = city ? [city.name, city.stateOrRegion, city.country].filter(Boolean).join(", ") : "";
        selectedCityText.textContent = label;
        selectedCity.hidden = !city;
        submitButton.disabled = !city;
        submitHint.textContent = city ? "" : "Choose a city first.";
    }

    async function loadSuggestions(query) {
        if (query.length < 2) {
            clearSuggestions();
            searchMessage.textContent = query.length === 0 ? "" : "Enter at least two characters.";
            return;
        }

        requestController?.abort();
        requestController = new AbortController();

        try {
            const response = await fetch(
                `${suggestionsUrl}?query=${encodeURIComponent(query)}`,
                { signal: requestController.signal });

            if (!response.ok) {
                throw new Error(`City search failed with status ${response.status}.`);
            }

            const cities = await response.json();
            clearSuggestions();
            searchMessage.textContent = cities.length === 0 ? "No cities found." : "";

            for (const city of cities) {
                const button = document.createElement("button");
                button.type = "button";
                button.className = "suggestion";
                button.setAttribute("role", "option");
                button.textContent = city.name;

                const details = document.createElement("small");
                details.textContent = [city.stateOrRegion, city.country].filter(Boolean).join(", ");
                button.appendChild(details);

                button.addEventListener("click", () => {
                    searchInput.value = city.name;
                    clearSuggestions();
                    setCity(city);
                });

                suggestions.appendChild(button);
            }
        } catch (error) {
            if (error.name === "AbortError") {
                return;
            }

            console.error("Could not load city suggestions.", error);
            clearSuggestions();
            searchMessage.textContent = "Could not load suggestions. Please try again.";
        }
    }

    searchInput.addEventListener("input", () => {
        clearTimeout(debounceTimeout);
        setCity(null);
        searchMessage.textContent = "";
        debounceTimeout = setTimeout(() => loadSuggestions(searchInput.value.trim()), 250);
    });

    // Close the suggestion list when clicking somewhere else on the page.
    document.addEventListener("click", event => {
        if (!event.target.closest(".location-field")) {
            clearSuggestions();
        }
    });

    form.addEventListener("submit", event => {
        if (!cityName.value || !cityLatitude.value || !cityLongitude.value) {
            event.preventDefault();
            searchMessage.textContent = "Select a city from the suggestions first.";
            return;
        }

        // Fetching decades of weather takes a few seconds, so show that something is happening.
        submitButton.classList.add("is-loading");
        submitButton.disabled = true;
        submitText.textContent = "Analysing past springs…";

        // Open-Meteo sometimes takes over a minute for 80 years of data (we've seen 67 s). If we're still waiting
        // after 10 seconds, say so, so the user doesn't think the page is stuck. If the answer comes sooner,
        // the browser moves on to the results page and this timer never runs.
        slowRequestTimer = setTimeout(() => {
            submitText.textContent = "Still waiting for Open-Meteo…";
            submitHint.textContent = "Large requests can take up to a minute.";
        }, 10000);
    });

    // When the user comes back with the browser's Back button, the page can be restored
    // from cache with the button still in its loading state, so reset it.
    window.addEventListener("pageshow", () => {
        clearTimeout(slowRequestTimer); // an old timer must not change the text on the restored page
        submitButton.classList.remove("is-loading");
        submitText.textContent = "Find sowing date";
        submitHint.textContent = cityLatitude.value ? "" : "Choose a city first.";
        submitButton.disabled = !cityLatitude.value;
    });
}

// ---------- Risk picker (front page AND results page, see _RiskPicker.cshtml) ----------
for (const picker of document.querySelectorAll(".risk-picker")) {
    const select = picker.querySelector(".risk-select");
    const customField = picker.querySelector(".risk-custom");
    const input = picker.querySelector(".risk-input");

    // Only the results page form has data-auto-submit: there a new choice recalculates straight away.
    // On the front page this is null, and "?." below then simply does nothing.
    const autoSubmitForm = picker.closest("form[data-auto-submit]");

    // Show the number field only while "Custom…" is chosen.
    function showOrHideCustomField() {
        customField.hidden = select.value !== "custom";
    }

    select.addEventListener("change", () => {
        showOrHideCustomField();
        if (select.value === "custom") {
            input.focus();
            return;
        }
        input.value = select.value;
        // requestSubmit() (unlike submit()) runs the browser's checks first, just like clicking a submit button.
        autoSubmitForm?.requestSubmit();
    });

    // "change" fires when the user leaves the field after typing (not on every key press).
    // Pressing Enter in the field submits the form by itself.
    input.addEventListener("change", () => autoSubmitForm?.requestSubmit());

    if (autoSubmitForm) {
        autoSubmitForm.addEventListener("submit", event => {
            // Enter can trigger both the Enter-submit and "change", so only let the first one through.
            if (autoSubmitForm.classList.contains("is-updating")) {
                event.preventDefault();
                return;
            }
            // Fetching the weather again takes a few seconds, so fade the page while we wait.
            autoSubmitForm.classList.add("is-updating");
        });
    }

    // When coming back with the Back button, the browser can restore old form values, so sync everything again.
    window.addEventListener("pageshow", () => {
        showOrHideCustomField();
        autoSubmitForm?.classList.remove("is-updating");
    });
}
