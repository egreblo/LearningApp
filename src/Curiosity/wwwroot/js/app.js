window.curiosity = {
    // Pomakni popis poruka na kraj (nakon novog odgovora).
    scrollToEnd(element) {
        if (element) {
            element.scrollTo({ top: element.scrollHeight, behavior: "smooth" });
        }
    },
};
