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
    });

    // When the user comes back with the browser's Back button, the page can be restored
    // from cache with the button still in its loading state, so reset it.
    window.addEventListener("pageshow", () => {
        submitButton.classList.remove("is-loading");
        submitText.textContent = "Find sowing date";
        submitButton.disabled = !cityLatitude.value;
    });
}
