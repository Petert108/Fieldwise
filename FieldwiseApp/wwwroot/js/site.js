const form = document.getElementById("city-search-form");

if (form) {
    const searchInput = document.getElementById("search-input");
    const suggestions = document.getElementById("suggestions");
    const searchMessage = document.getElementById("search-message");
    const searchButton = document.getElementById("search-button");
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

    function clearSelectedCity() {
        cityName.value = "";
        cityCountry.value = "";
        cityState.value = "";
        cityLatitude.value = "";
        cityLongitude.value = "";
    }

    async function loadSuggestions(query) {
        if (query.length < 2) {
            clearSuggestions();
            searchMessage.textContent = "Enter at least two characters.";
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
                button.className = "list-group-item list-group-item-action";
                button.textContent = [city.name, city.stateOrRegion, city.country]
                    .filter(Boolean)
                    .join(", ");

                button.addEventListener("click", () => {
                    searchInput.value = city.name;
                    clearSuggestions();

                    cityName.value = city.name;
                    cityCountry.value = city.country;
                    cityState.value = city.stateOrRegion ?? "";
                    // String() always uses a dot as decimal separator (55.78), which is what
                    // [FromQuery] in the controller expects, whatever language the server runs in.
                    cityLatitude.value = String(city.latitude);
                    cityLongitude.value = String(city.longitude);

                    form.requestSubmit();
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
        clearSelectedCity();
        searchMessage.textContent = "";
        debounceTimeout = setTimeout(() => loadSuggestions(searchInput.value.trim()), 250);
    });

    form.addEventListener("submit", event => {
        if (!cityName.value || !cityLatitude.value || !cityLongitude.value) {
            event.preventDefault();
            searchMessage.textContent = "Select a city from the suggestions first.";
        }
    });

    searchButton.addEventListener("click", () => loadSuggestions(searchInput.value.trim()));
}
