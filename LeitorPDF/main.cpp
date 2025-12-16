#include <iostream>
using namespace std;


int main() {
    ios::sync_with_stdio(false);
    cin.tie(nullptr);

    int par;
    cin >> par;

    long long soma = 0;
    for (int i = 0; i < par; i ++) {
        int x;
        cin >> x;
        if (x % 2 == 0) soma += x;
    }

    cout << soma << "\n";
    return 0;
}

