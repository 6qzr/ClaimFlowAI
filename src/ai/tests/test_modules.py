from app.modules import all_modules


def test_each_trainee_owns_exactly_one_module_with_a_unique_prefix():
    modules = all_modules()

    assert sorted(m.owner for m in modules) == ["T1", "T2", "T3", "T4", "T5"]
    assert len({m.prefix for m in modules}) == len(modules)
