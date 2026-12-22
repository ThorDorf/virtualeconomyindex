"""Tests of infrastructure/publish/check_site.py. Run: python3 -m unittest infrastructure/tests/test_check_site.py"""

import importlib.util
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / "publish" / "check_site.py"
specification = importlib.util.spec_from_file_location("check_site", SCRIPT)
check_site = importlib.util.module_from_spec(specification)
specification.loader.exec_module(check_site)

FILLER = "word " * 60


def page(content, words=FILLER):
    return f"<html><body><main><h1>Title</h1>{content}<p>{words}</p></main></body></html>"


def item(headline, *offers):
    rows = "".join(f"<tr><td>Shop</td><td>${offer:,.2f}</td><td>$9,999.00</td></tr>" for offer in offers)
    return page(
        f'<span class="price-display__value">${headline:,.2f}</span>'
        f'<section aria-labelledby="item-marketplaces-heading"><table>{rows}</table></section>'
    )


def kinds(html, path="/cs2/"):
    return [problem for problem, _ in check_site.problems_of(html, path)[0]]


class ProblemTests(unittest.TestCase):
    def test_a_good_page_has_no_problem(self):
        self.assertEqual([], kinds(page('<button data-text="Copied {0}">Copy</button><script>"<partial {0}"</script>')))

    def test_a_component_tag_and_a_placeholder_are_unrendered(self):
        self.assertEqual(["unrendered markup"], kinds(page('<partial name="_Rows.cshtml" />')))
        self.assertEqual(["unrendered markup"], kinds(page("<p>{0} items</p>")))
        self.assertEqual(["unrendered markup"], kinds(page("<p>{{index-value:cs2-100}}</p>")))

    def test_a_page_with_a_few_words_is_empty(self):
        self.assertEqual(["empty page"], kinds(page("", words="Nothing here")))

    def test_a_market_value_of_zero(self):
        self.assertEqual(["zero price"], kinds(page("<p>$0.00</p>")))
        self.assertEqual(["zero price"], kinds(page("<p>It is worth $0.00.</p>")))
        self.assertEqual([], kinds(page("<p>$10.00</p>")))

    def test_a_price_far_from_the_offers(self):
        self.assertEqual(["far-off price"], kinds(item(145080.00, 0.03, 0.04, 290160.00), "/cs2/items/graffiti/"))
        self.assertEqual([], kinds(item(31.65, 30.85, 32.10, 45.00), "/cs2/items/ak-47-redline/"))


class WalkTests(unittest.TestCase):
    def test_an_odd_address_is_reported_and_does_not_stop_the_walk(self):
        for path in ("/caf\u00e9/", "/two words/", ":port/"):
            status, _, html = check_site.fetch("http://127.0.0.1:1" + path, 1)
            self.assertIsInstance(status, str)
            self.assertIsNone(html)

    def test_it_follows_links_once_and_names_the_page_a_dead_link_is_on(self):
        pages = {
            "/": page('<a href="/cs2/">Hub</a><a href="https://elsewhere.example/">Out</a><a href="/go/shop/">Buy</a>'),
            "/cs2/": page('<a href="/">Home</a><a href="gone/#top">Gone</a><a rel="nofollow" href="/cs2/?sort=price">Sort</a>'),
        }
        read = []

        def fetch(address, _):
            path = address.removeprefix("https://site.example")
            read.append(path)
            return (200, address, pages[path]) if path in pages else (404, address, None)

        count, found = check_site.walk("https://site.example", 10, 5, 0, read=fetch)

        self.assertEqual(["/", "/cs2/", "/cs2/gone/"], read)
        self.assertEqual(3, count)
        self.assertEqual([("dead link", "/cs2/gone/", "404, linked from /cs2/")], found)

    def test_one_kind_of_page_cannot_use_up_the_walk(self):
        links = "".join(f'<a href="/cs2/items/item-{number}/">Item</a>' for number in range(20))
        count, _ = check_site.walk("https://site.example", 100, 5, 0, read=lambda address, _: (200, address, page(links)))
        self.assertEqual(6, count)


if __name__ == "__main__":
    unittest.main()
